// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GearheadMechPro.Web.Workers;

/// <summary>What a worker is started with.</summary>
public sealed record WorkerStartInfo(
    string Executable,
    string SessionDirectory,
    string WorkDirectory,
    JsonObject Settings,
    int Port,
    string Token,
    bool ReadOnly,
    int RequestTimeoutSeconds,
    TimeSpan StartupTimeout,
    long MemoryLimitBytes,
    bool KillWithHost);

/// <summary>
/// One Gearhead Mech Pro process started without a window (-g No) and with its automation server on (--rpc On):
/// the engine of one browser session. Its endpoint listens on 127.0.0.1 with a token only the host knows.
/// </summary>
public sealed class WorkerProcess : IAsyncDisposable
{
    private const int LogTailLines = 200;
    private readonly Process _process;
    private readonly WindowsJobObject? _job;
    private readonly StreamWriter? _log;
    private readonly object _logLock = new();
    private readonly LinkedList<string> _tail = new();

    public int ProcessId => _process.Id;
    public int Port { get; private set; }
    public McpWorkerClient Client { get; private set; } = null!;
    public string SessionDirectory { get; }
    public string TempDirectory { get; }
    public string LogPath { get; }
    public bool HasExited
    {
        get
        {
            try { return _process.HasExited; }
            catch (InvalidOperationException) { return true; }
        }
    }
    public int? ExitCode => HasExited ? _process.ExitCode : null;

    private WorkerProcess(Process process, WindowsJobObject? job, string sessionDirectory, string tempDirectory,
                          string logPath, StreamWriter? log)
    {
        _process = process;
        _job = job;
        SessionDirectory = sessionDirectory;
        TempDirectory = tempDirectory;
        LogPath = logPath;
        _log = log;
    }

    public static async Task<WorkerProcess> StartAsync(WorkerStartInfo info, HttpClient http, ILogger logger,
                                                       CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(info.SessionDirectory);
        Directory.CreateDirectory(info.WorkDirectory);
        string tempDirectory = Path.Combine(info.SessionDirectory, "temp");
        Directory.CreateDirectory(tempDirectory);
        string settingsPath = Path.Combine(info.SessionDirectory, "settings.json");
        WorkerSettingsWriter.Write(settingsPath, info.Settings);
        string logPath = Path.Combine(info.SessionDirectory, "worker.log");

        // The console host (.com) is waited on by nothing here, but its output - everything the output window
        // shows - is captured into the worker log
        bool captureOutput = info.Executable.EndsWith(".com", StringComparison.OrdinalIgnoreCase);
        ProcessStartInfo startInfo = new()
        {
            FileName = info.Executable,
            WorkingDirectory = Path.GetDirectoryName(info.Executable)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = captureOutput,
            RedirectStandardError = captureOutput,
            RedirectStandardInput = captureOutput
        };
        startInfo.ArgumentList.Add("-g");
        startInfo.ArgumentList.Add("No");
        startInfo.ArgumentList.Add("--rpc");
        startInfo.ArgumentList.Add(info.ReadOnly ? "ReadOnly" : "On");
        startInfo.ArgumentList.Add("--rpcPort");
        startInfo.ArgumentList.Add(info.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--rpcTimeout");
        startInfo.ArgumentList.Add(Math.Clamp(info.RequestTimeoutSeconds, 5, 600).ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--settings");
        startInfo.ArgumentList.Add(settingsPath);
        startInfo.ArgumentList.Add("-w");
        startInfo.ArgumentList.Add(info.WorkDirectory);
        // The temporary files of the session (pictures, journals, Python) stay in its folder and go with it
        startInfo.Environment["TEMP"] = tempDirectory;
        startInfo.Environment["TMP"] = tempDirectory;

        StreamWriter? log = null;
        if (captureOutput)
        {
            log = new StreamWriter(new FileStream(logPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            {
                AutoFlush = true
            };
        }
        else File.WriteAllText(logPath, "The worker was started from a window launcher; its output is not captured." +
                                        Environment.NewLine);

        WindowsJobObject? job = null;
        if (info.KillWithHost || info.MemoryLimitBytes > 0)
        {
            try
            {
                job = new WindowsJobObject(info.KillWithHost, info.MemoryLimitBytes);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "The job object of a worker could not be created; it runs without one.");
            }
        }

        Process process = new() { StartInfo = startInfo, EnableRaisingEvents = true };
        WorkerProcess worker = new(process, job, info.SessionDirectory, tempDirectory, logPath, log);
        if (captureOutput)
        {
            process.OutputDataReceived += (_, e) => worker.AppendLog(e.Data);
            process.ErrorDataReceived += (_, e) => worker.AppendLog(e.Data);
        }
        if (!process.Start())
            throw new WorkerException("The Gearhead Mech Pro worker could not be started.", StatusCodes.Status500InternalServerError);
        if (captureOutput)
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.StandardInput.Close();
        }
        try
        {
            job?.Assign(process);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Worker {Pid} could not be put into its job object.", process.Id);
        }

        try
        {
            await worker.WaitUntilReadyAsync(info, http, cancellationToken);
        }
        catch
        {
            await worker.KillAsync();
            throw;
        }
        logger.LogInformation("Worker {Pid} of session folder {Folder} answers on port {Port}.", process.Id,
                              info.SessionDirectory, worker.Port);
        return worker;
    }

    /// <summary>The last lines of the worker's output, for an error message.</summary>
    public string GetLogTail(int lines = 30)
    {
        lock (_logLock)
        {
            return string.Join(Environment.NewLine, _tail.Skip(Math.Max(0, _tail.Count - lines)));
        }
    }

    private void AppendLog(string? line)
    {
        if (line == null) return;
        lock (_logLock)
        {
            try { _log?.WriteLine(line); }
            catch (ObjectDisposedException) { }
            _tail.AddLast(line);
            while (_tail.Count > LogTailLines) _tail.RemoveFirst();
        }
    }

    // The worker writes a session file named after its process id once its endpoint is open, with the port it
    // found free (it takes the next one when the one it was given is taken) - the endpoint is then asked to
    // initialize, which is the proof that the token is the one it was given
    private async Task WaitUntilReadyAsync(WorkerStartInfo info, HttpClient http, CancellationToken cancellationToken)
    {
        string sessionFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                          "GearheadMechPro", "sessions", _process.Id + ".json");
        Stopwatch watch = Stopwatch.StartNew();
        Exception? lastError = null;
        while (watch.Elapsed < info.StartupTimeout)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (HasExited)
            {
                throw new WorkerException("The Gearhead Mech Pro worker ended while starting (exit code " + ExitCode + "). " +
                                          GetLogTail(), StatusCodes.Status500InternalServerError);
            }
            int port = ReadPort(sessionFile) ?? 0;
            if (port > 0)
            {
                McpWorkerClient client = new(http, new Uri("http://127.0.0.1:" + port + "/mcp"), info.Token);
                try
                {
                    await client.InitializeAsync(cancellationToken);
                    Port = port;
                    Client = client;
                    return;
                }
                catch (WorkerException exception)
                {
                    lastError = exception;
                }
            }
            await Task.Delay(500, cancellationToken);
        }
        throw new WorkerException("The Gearhead Mech Pro worker did not open its endpoint within " +
                                  (int)info.StartupTimeout.TotalSeconds + " s." +
                                  (lastError == null ? "" : " " + lastError.Message) + " " + GetLogTail(),
                                  StatusCodes.Status504GatewayTimeout);
    }

    private static int? ReadPort(string sessionFile)
    {
        try
        {
            if (!File.Exists(sessionFile)) return null;
            using FileStream stream = new(sessionFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            JsonNode? node = JsonNode.Parse(stream);
            int port = node?["port"]?.GetValue<int>() ?? 0;
            return port > 0 ? port : null;
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException
                                                       or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Asks the worker to close (the model is not saved), and kills it when it does not close in time.</summary>
    public async Task StopAsync(TimeSpan grace)
    {
        if (!HasExited)
        {
            try
            {
                JsonObject arguments = new() { ["discard_changes"] = true };
                await Client.CallToolAsync("exit_session", arguments, TimeSpan.FromSeconds(10), CancellationToken.None);
            }
            catch (Exception)
            {
                // A worker that does not answer is killed below
            }
            using CancellationTokenSource timeout = new(grace);
            try
            {
                await _process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }
        await KillAsync();
    }

    public Task KillAsync()
    {
        try
        {
            if (!HasExited) _process.Kill(entireProcessTree: true);
        }
        catch (Exception)
        {
            // Already gone
        }
        _job?.Terminate();
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        await KillAsync();
        _job?.Dispose();
        lock (_logLock)
        {
            _log?.Dispose();
        }
        _process.Dispose();
    }
}
