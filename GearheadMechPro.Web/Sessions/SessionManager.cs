// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Storage;
using GearheadMechPro.Web.Workers;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Sessions;

/// <summary>The sessions of every user on this server and the worker processes behind them.</summary>
public sealed class SessionManager
{
    public const string HttpClientName = "workers";
    private readonly ConcurrentDictionary<string, WebSession> _sessions = new(StringComparer.Ordinal);
    private readonly HashSet<int> _reservedPorts = new();
    private readonly object _startLock = new();
    private readonly IOptionsMonitor<GearheadWebOptions> _options;
    private readonly WorkspaceStore _store;
    private readonly WorkerLocator _locator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<SessionManager> _logger;

    public SessionManager(IOptionsMonitor<GearheadWebOptions> options, WorkspaceStore store, WorkerLocator locator,
                          IHttpClientFactory httpClientFactory, ILogger<SessionManager> logger)
    {
        _options = options;
        _store = store;
        _locator = locator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public IReadOnlyCollection<WebSession> All => _sessions.Values.ToList();

    public IReadOnlyList<WebSession> List(ClaimsPrincipal user)
    {
        string name = UserIdentity.RequireUserName(user);
        bool all = UserIdentity.IsAdministrator(user);
        return _sessions.Values.Where(s => all || string.Equals(s.Owner, name, StringComparison.OrdinalIgnoreCase))
                               .OrderBy(s => s.CreatedUtc).ToList();
    }

    /// <summary>The session, if the user owns it or is an administrator.</summary>
    public WebSession Get(string id, ClaimsPrincipal user)
    {
        if (!_sessions.TryGetValue(id, out WebSession? session))
            throw new WorkerException("There is no session " + id + ".", StatusCodes.Status404NotFound);
        string name = UserIdentity.RequireUserName(user);
        if (!string.Equals(session.Owner, name, StringComparison.OrdinalIgnoreCase) && !UserIdentity.IsAdministrator(user))
            throw new WorkerException("The session belongs to another user.", StatusCodes.Status403Forbidden);
        return session;
    }

    public async Task<WebSession> CreateAsync(ClaimsPrincipal user, string? name, CancellationToken cancellationToken)
    {
        string owner = UserIdentity.RequireUserName(user);
        GearheadWebOptions options = _options.CurrentValue;
        string executable = _locator.RequireExecutable();
        string id = NewId();
        string workDirectory = _store.GetWorkspace(owner);
        string sessionDirectory = Path.Combine(_store.GetSessionsRoot(), id);
        WebSession session;
        lock (_startLock)
        {
            int live = _sessions.Values.Count(s => s.State is SessionState.Starting or SessionState.Ready);
            if (live >= options.Limits.MaxSessions)
                throw new WorkerException("The server runs the most sessions it may (" + options.Limits.MaxSessions +
                                          "). Close one or try later.", StatusCodes.Status429TooManyRequests);
            int mine = _sessions.Values.Count(s => s.State is SessionState.Starting or SessionState.Ready &&
                                                   string.Equals(s.Owner, owner, StringComparison.OrdinalIgnoreCase));
            if (mine >= options.Limits.MaxSessionsPerUser)
                throw new WorkerException("You have the most sessions a user may have (" + options.Limits.MaxSessionsPerUser +
                                          "). Close one first.", StatusCodes.Status429TooManyRequests);
            string label = string.IsNullOrWhiteSpace(name) ? "Session " + (mine + 1) : name.Trim();
            session = new WebSession(id, owner, label.Length > 80 ? label.Substring(0, 80) : label, sessionDirectory,
                                     workDirectory);
            session.Port = ReservePort(options.Workers);
            _sessions[id] = session;
        }

        try
        {
            _store.ProvisionSamples(owner, _locator.FindModelsFolder(executable));
            string token = SecretHasher.NewWorkerToken();
            JsonObject settings = WorkerSettingsWriter.LoadTemplate(_locator.FindSettingsTemplate(executable));
            WorkerSettingsWriter.Merge(settings, LoadUserSettings(owner));
            WorkerSettingsWriter.Apply(settings, new WorkerSettingsWriter.WorkerSettings(
                session.Port, token, options.Workers.ReadOnly, options.Workers.RequestTimeoutSeconds, workDirectory,
                _locator.ResolveCalculix(executable), options.Solver.NumberOfCpus));
            WorkerStartInfo startInfo = new(executable, sessionDirectory, workDirectory, settings, session.Port, token,
                                            options.Workers.ReadOnly, options.Workers.RequestTimeoutSeconds,
                                            TimeSpan.FromSeconds(Math.Max(10, options.Workers.StartupTimeoutSeconds)),
                                            (long)Math.Max(0, options.Workers.MemoryLimitMegabytes) * 1024 * 1024,
                                            options.Workers.KillWorkersWithHost);
            session.Worker = await WorkerProcess.StartAsync(startInfo, _httpClientFactory.CreateClient(HttpClientName),
                                                            _logger, cancellationToken);
            lock (_startLock)
            {
                if (session.Worker.Port != session.Port)
                {
                    _reservedPorts.Remove(session.Port);
                    session.Port = session.Worker.Port;
                    _reservedPorts.Add(session.Port);
                }
            }
            session.State = SessionState.Ready;
            session.Touch();
            _logger.LogInformation("Session {Id} of {Owner} is ready (worker {Pid}).", id, owner, session.Worker.ProcessId);
            return session;
        }
        catch (Exception exception)
        {
            session.State = SessionState.Failed;
            session.Error = exception.Message;
            ReleasePort(session.Port);
            _logger.LogError(exception, "Session {Id} of {Owner} could not be started.", id, owner);
            throw;
        }
    }

    public async Task StopAsync(WebSession session)
    {
        if (session.State is SessionState.Stopping or SessionState.Stopped) return;
        session.State = SessionState.Stopping;
        try
        {
            if (session.Worker != null)
            {
                await session.Worker.StopAsync(TimeSpan.FromSeconds(15));
                await session.Worker.DisposeAsync();
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Session {Id} did not stop cleanly.", session.Id);
        }
        finally
        {
            session.State = SessionState.Stopped;
            ReleasePort(session.Port);
            _sessions.TryRemove(session.Id, out _);
            TryDeleteTemp(session);
            _logger.LogInformation("Session {Id} of {Owner} is closed.", session.Id, session.Owner);
        }
    }

    public async Task StopAllAsync()
    {
        await Task.WhenAll(_sessions.Values.ToList().Select(StopAsync));
    }

    /// <summary>Calls a tool of the session's worker, noticing a worker that is gone.</summary>
    public async Task<ToolResult> CallAsync(WebSession session, string tool, JsonObject? arguments, TimeSpan timeout,
                                            CancellationToken cancellationToken)
    {
        McpWorkerClient client = RequireClient(session);
        session.Touch();
        try
        {
            return await client.CallToolAsync(tool, arguments, timeout, cancellationToken);
        }
        catch (WorkerException) when (session.Worker != null && session.Worker.HasExited)
        {
            MarkCrashed(session);
            throw new WorkerException("The session's worker has ended (exit code " + session.Worker.ExitCode + "). " +
                                      "Its unsaved changes are lost; start a new session. " + session.Worker.GetLogTail(10),
                                      StatusCodes.Status410Gone);
        }
    }

    public McpWorkerClient RequireClient(WebSession session)
    {
        if (session.State == SessionState.Starting)
            throw new WorkerException("The session is still starting.", StatusCodes.Status409Conflict);
        if (session.State != SessionState.Ready || session.Worker == null)
            throw new WorkerException("The session is not running" + (session.Error == null ? "." : ": " + session.Error),
                                      StatusCodes.Status410Gone);
        if (session.Worker.HasExited)
        {
            MarkCrashed(session);
            throw new WorkerException("The session's worker has ended (exit code " + session.Worker.ExitCode + "). " +
                                      session.Worker.GetLogTail(10), StatusCodes.Status410Gone);
        }
        return session.Worker.Client;
    }

    public void MarkCrashed(WebSession session)
    {
        if (session.State != SessionState.Ready) return;
        session.State = SessionState.Failed;
        session.Error = "The worker ended unexpectedly (exit code " + session.Worker?.ExitCode + ").";
        ReleasePort(session.Port);
        _logger.LogError("The worker of session {Id} of {Owner} ended unexpectedly.", session.Id, session.Owner);
    }

    /// <summary>Forgets a failed session.</summary>
    public async Task RemoveAsync(WebSession session)
    {
        if (session.State is SessionState.Ready or SessionState.Starting) await StopAsync(session);
        else
        {
            if (session.Worker != null) await session.Worker.DisposeAsync();
            _sessions.TryRemove(session.Id, out _);
            ReleasePort(session.Port);
            TryDeleteTemp(session);
        }
    }

    private JsonObject? LoadUserSettings(string owner)
    {
        string path = _store.GetUserSettingsPath(owner);
        if (!File.Exists(path)) return null;
        try
        {
            return JsonNode.Parse(File.ReadAllText(path)) as JsonObject;
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "The settings of {Owner} cannot be read; the defaults are used.", owner);
            return null;
        }
    }

    private int ReservePort(WorkerOptions options)
    {
        int start = Math.Clamp(options.PortRangeStart, 1024, 65000);
        int end = Math.Clamp(Math.Max(options.PortRangeEnd, start), start, 65535);
        for (int port = start; port <= end; port++)
        {
            if (_reservedPorts.Contains(port) || !IsPortFree(port)) continue;
            _reservedPorts.Add(port);
            return port;
        }
        throw new WorkerException("No free port is left in " + start + "-" + end + " for a worker.",
                                  StatusCodes.Status503ServiceUnavailable);
    }

    private void ReleasePort(int port)
    {
        lock (_startLock) _reservedPorts.Remove(port);
    }

    private static bool IsPortFree(int port)
    {
        try
        {
            using TcpListener listener = new(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static string NewId()
    {
        const string alphabet = "abcdefghijkmnpqrstuvwxyz23456789";
        Span<byte> bytes = stackalloc byte[12];
        RandomNumberGenerator.Fill(bytes);
        char[] chars = new char[bytes.Length];
        for (int i = 0; i < bytes.Length; i++) chars[i] = alphabet[bytes[i] % alphabet.Length];
        return new string(chars);
    }

    // Folders of sessions of an earlier run of the host (ended by a crash or a kill) hold nothing live: their
    // settings and temporary files go, their logs stay
    public void CleanStaleSessionFolders()
    {
        foreach (string folder in Directory.EnumerateDirectories(_store.GetSessionsRoot()))
        {
            if (_sessions.ContainsKey(Path.GetFileName(folder))) continue;
            try
            {
                string temp = Path.Combine(folder, "temp");
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
                string settings = Path.Combine(folder, "settings.json");
                if (File.Exists(settings)) File.Delete(settings);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogDebug(exception, "The stale session folder {Folder} could not be cleaned.", folder);
            }
        }
    }

    // The temporary files go, and so does the settings file, which holds the worker's token; the log stays for diagnosis
    private void TryDeleteTemp(WebSession session)
    {
        try
        {
            string temp = Path.Combine(session.SessionDirectory, "temp");
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            string settings = Path.Combine(session.SessionDirectory, "settings.json");
            if (File.Exists(settings)) File.Delete(settings);
        }
        catch (Exception exception)
        {
            _logger.LogDebug(exception, "The temporary folder of session {Id} could not be removed.", session.Id);
        }
    }
}
