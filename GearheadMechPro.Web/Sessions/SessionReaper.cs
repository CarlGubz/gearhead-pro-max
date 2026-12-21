// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Text.Json.Nodes;
using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Workers;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Sessions;

/// <summary>
/// Closes the sessions nobody uses any more - after saving their model into the autosave folder of the owner's
/// workspace - notices workers that ended by themselves, and closes every session when the server stops.
/// </summary>
public sealed class SessionReaper : BackgroundService
{
    private readonly SessionManager _sessions;
    private readonly IOptionsMonitor<GearheadWebOptions> _options;
    private readonly ILogger<SessionReaper> _logger;

    public SessionReaper(SessionManager sessions, IOptionsMonitor<GearheadWebOptions> options, ILogger<SessionReaper> logger)
    {
        _sessions = sessions;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _sessions.CleanStaleSessionFolders();
        using PeriodicTimer timer = new(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (WebSession session in _sessions.All)
            {
                try
                {
                    await CheckAsync(session, stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _logger.LogWarning(exception, "Session {Id} could not be checked.", session.Id);
                }
            }
        }
    }

    private async Task CheckAsync(WebSession session, CancellationToken cancellationToken)
    {
        if (session.State != SessionState.Ready || session.Worker == null) return;
        if (session.Worker.HasExited)
        {
            _sessions.MarkCrashed(session);
            return;
        }
        LimitOptions limits = _options.CurrentValue.Limits;
        if (limits.IdleTimeoutMinutes <= 0) return;
        if (DateTime.UtcNow - session.LastActivityUtc < TimeSpan.FromMinutes(limits.IdleTimeoutMinutes)) return;

        // An analysis that is still running keeps its session
        JsonObject running = new()
        {
            ["expression"] = "[n for n in pmx.jobs.get_names() if pmx.jobs[n].status in ('Running', 'InQueue')]"
        };
        ToolResult jobs = await session.Worker.Client.CallToolAsync("eval_expression", running, TimeSpan.FromSeconds(30),
                                                                    cancellationToken);
        if (jobs.Json?["value"] is JsonArray names && names.Count > 0)
        {
            session.Touch();
            return;
        }
        if (limits.AutosaveOnIdleClose) await AutosaveAsync(session, cancellationToken);
        _logger.LogInformation("Session {Id} of {Owner} was idle for {Minutes} minutes and is closed.", session.Id,
                               session.Owner, limits.IdleTimeoutMinutes);
        await _sessions.StopAsync(session);
    }

    private async Task AutosaveAsync(WebSession session, CancellationToken cancellationToken)
    {
        ToolResult status = await session.Worker!.Client.CallToolAsync("get_status", null, TimeSpan.FromSeconds(30),
                                                                       cancellationToken);
        bool unsaved = status.Json?["model"]?["hasUnsavedChanges"]?.GetValue<bool>() ?? false;
        int commands = status.Json?["model"]?["commandCount"]?.GetValue<int>() ?? 0;
        if (!unsaved || commands == 0) return;
        string folder = Path.Combine(session.WorkDirectory, "autosave");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, session.Id + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".ghp");
        JsonObject arguments = new() { ["source"] = "pmx.save(" + PythonLiteral.String(file) + ")", ["timeout"] = 300 };
        ToolResult saved = await session.Worker.Client.CallToolAsync("run_python", arguments, TimeSpan.FromSeconds(330),
                                                                     cancellationToken);
        if (saved.IsError) _logger.LogWarning("The autosave of session {Id} failed: {Text}", session.Id, saved.Text);
        else _logger.LogInformation("Session {Id} was saved to {File} before it was closed.", session.Id, file);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        _logger.LogInformation("Closing every session.");
        await _sessions.StopAllAsync();
    }
}
