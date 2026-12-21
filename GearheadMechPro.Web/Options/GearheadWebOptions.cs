// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

namespace GearheadMechPro.Web.Options;

/// <summary>The "Gearhead" section of appsettings.json.</summary>
public sealed class GearheadWebOptions
{
    public const string SectionName = "Gearhead";

    public WorkerOptions Workers { get; set; } = new();
    public StorageOptions Storage { get; set; } = new();
    public SolverOptions Solver { get; set; } = new();
    public LimitOptions Limits { get; set; } = new();
}

/// <summary>How the Gearhead Mech Pro worker processes are started.</summary>
public sealed class WorkerOptions
{
    /// <summary>
    /// The Gearhead Mech Pro launcher. GearheadMechPro.com (the console host) is preferred, because its output is
    /// captured into the worker log of the session. A relative path is taken from the content root of the web
    /// application. When empty, the usual places are searched: app\, ..\GearheadMechPro\bin\x64\Release and Debug.
    /// </summary>
    public string ExecutablePath { get; set; } = "";

    /// <summary>
    /// A settings.json to start every worker from (colors, meshing defaults, post-processing...). The web host
    /// writes the automation token, the port and the solver of each session over it. Empty uses the settings.json
    /// beside the executable when there is one, and the built-in defaults otherwise.
    /// </summary>
    public string SettingsTemplatePath { get; set; } = "";

    /// <summary>The first loopback port the workers' MCP endpoints are given.</summary>
    public int PortRangeStart { get; set; } = 18700;

    /// <summary>The last loopback port the workers' MCP endpoints are given.</summary>
    public int PortRangeEnd { get; set; } = 18999;

    /// <summary>How long a worker may take to open its endpoint.</summary>
    public int StartupTimeoutSeconds { get; set; } = 120;

    /// <summary>How long the automation server of a worker waits for a call before it answers with a call id.</summary>
    public int RequestTimeoutSeconds { get; set; } = 120;

    /// <summary>Starts the workers with the automation server in read only mode (no change to any model).</summary>
    public bool ReadOnly { get; set; }

    /// <summary>
    /// The most memory one worker and the processes it starts (meshers, CalculiX) may commit, in megabytes.
    /// 0 for no limit. Enforced with a Windows job object.
    /// </summary>
    public int MemoryLimitMegabytes { get; set; }

    /// <summary>Kills the workers when the web host stops, also when it is killed (Windows job object).</summary>
    public bool KillWorkersWithHost { get; set; } = true;
}

/// <summary>Where the files of the users and the sessions are kept.</summary>
public sealed class StorageOptions
{
    /// <summary>The data root. Relative paths are taken from the content root. Must be writable by the host account.</summary>
    public string DataRoot { get; set; } = "App_Data";

    /// <summary>The largest file a user may upload, in megabytes.</summary>
    public long MaxUploadMegabytes { get; set; } = 2048;

    /// <summary>The most a user may store, in megabytes. 0 for no quota.</summary>
    public long QuotaMegabytes { get; set; }

    /// <summary>Copies the sample models shipped beside the worker into every new workspace (Models folder).</summary>
    public bool ProvisionSampleModels { get; set; } = true;
}

/// <summary>The analysis settings written into the worker settings of every session.</summary>
public sealed class SolverOptions
{
    /// <summary>The CalculiX executable. Relative paths are taken from the folder of the worker executable.</summary>
    public string CalculixExecutable { get; set; } = @"Solver\ccx_dynamic.exe";

    /// <summary>The number of processors an analysis uses. 0 uses the template.</summary>
    public int NumberOfCpus { get; set; } = 4;
}

/// <summary>Limits of the sessions.</summary>
public sealed class LimitOptions
{
    /// <summary>The most sessions (worker processes) that run at once on this server.</summary>
    public int MaxSessions { get; set; } = 8;

    /// <summary>The most sessions one user may have at once.</summary>
    public int MaxSessionsPerUser { get; set; } = 2;

    /// <summary>A session nobody used for this long is saved to the autosave folder and closed. 0 never closes one.</summary>
    public int IdleTimeoutMinutes { get; set; } = 120;

    /// <summary>Saves the model of an idle session before it is closed.</summary>
    public bool AutosaveOnIdleClose { get; set; } = true;
}
