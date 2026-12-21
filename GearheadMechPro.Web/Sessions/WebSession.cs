// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using GearheadMechPro.Web.Workers;

namespace GearheadMechPro.Web.Sessions;

public enum SessionState
{
    Starting,
    Ready,
    Failed,
    Stopping,
    Stopped
}

/// <summary>A browser session: one model, one worker process, one owner.</summary>
public sealed class WebSession
{
    private long _lastActivityTicks;

    public string Id { get; }
    public string Owner { get; }
    public string Name { get; set; }
    public DateTime CreatedUtc { get; } = DateTime.UtcNow;
    public DateTime LastActivityUtc => new(Interlocked.Read(ref _lastActivityTicks), DateTimeKind.Utc);
    public SessionState State { get; set; } = SessionState.Starting;
    public string? Error { get; set; }
    public int Port { get; set; }
    public WorkerProcess? Worker { get; set; }
    public string SessionDirectory { get; }
    public string WorkDirectory { get; }

    /// <summary>One viewport picture at a time: a newer request waits for the one being drawn.</summary>
    public SemaphoreSlim RenderGate { get; } = new(1, 1);

    public WebSession(string id, string owner, string name, string sessionDirectory, string workDirectory)
    {
        Id = id;
        Owner = owner;
        Name = name;
        SessionDirectory = sessionDirectory;
        WorkDirectory = workDirectory;
        Touch();
    }

    public void Touch() => Interlocked.Exchange(ref _lastActivityTicks, DateTime.UtcNow.Ticks);

    public object ToSummary() => new
    {
        id = Id,
        name = Name,
        owner = Owner,
        state = State.ToString(),
        error = Error,
        createdUtc = CreatedUtc,
        lastActivityUtc = LastActivityUtc,
        processId = Worker != null && !Worker.HasExited ? Worker.ProcessId : (int?)null
    };
}
