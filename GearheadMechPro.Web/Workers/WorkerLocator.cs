// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using GearheadMechPro.Web.Options;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Workers;

/// <summary>Finds the Gearhead Mech Pro launcher the workers are started from, and the files beside it.</summary>
public sealed class WorkerLocator
{
    private readonly IWebHostEnvironment _environment;
    private readonly IOptionsMonitor<GearheadWebOptions> _options;

    public WorkerLocator(IWebHostEnvironment environment, IOptionsMonitor<GearheadWebOptions> options)
    {
        _environment = environment;
        _options = options;
    }

    /// <summary>The launcher, or null with the places that were searched.</summary>
    public string? FindExecutable(out List<string> searched)
    {
        searched = new List<string>();
        string configured = _options.CurrentValue.Workers.ExecutablePath;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            string path = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, configured));
            searched.Add(path);
            return File.Exists(path) ? path : null;
        }
        string root = _environment.ContentRootPath;
        // A packaged release has the worker in app\, which wins
        foreach (string folder in new[] { Path.Combine(root, "app"), Path.Combine(root, "..", "app") })
        {
            string? packaged = FindIn(folder, searched);
            if (packaged != null) return packaged;
        }
        // In the repository, the build of the desktop application made last: the one with the latest changes
        string[] builds =
        {
            Path.Combine(root, "..", "GearheadMechPro", "bin", "x64", "Release"),
            Path.Combine(root, "..", "GearheadMechPro", "bin", "x64", "Debug"),
            Path.Combine(root, "..", "..", "..", "..", "..", "GearheadMechPro", "bin", "x64", "Release"),
            Path.Combine(root, "..", "..", "..", "..", "..", "GearheadMechPro", "bin", "x64", "Debug")
        };
        List<string> found = new();
        foreach (string folder in builds)
        {
            string? path = FindIn(folder, searched);
            if (path != null) found.Add(path);
        }
        return found.OrderByDescending(path => File.GetLastWriteTimeUtc(Path.Combine(Path.GetDirectoryName(path)!, "lib",
                                                                                     "GearheadMechPro.dll")))
                    .FirstOrDefault();
    }

    private static string? FindIn(string folder, List<string> searched)
    {
        foreach (string name in new[] { "GearheadMechPro.com", "GearheadMechPro.exe" })
        {
            string path = Path.GetFullPath(Path.Combine(folder, name));
            searched.Add(path);
            if (File.Exists(path)) return path;
        }
        return null;
    }

    public string RequireExecutable()
    {
        string? path = FindExecutable(out List<string> searched);
        if (path != null) return path;
        throw new WorkerException("The Gearhead Mech Pro launcher was not found. Set Gearhead:Workers:ExecutablePath. " +
                                  "Searched: " + string.Join("; ", searched), StatusCodes.Status503ServiceUnavailable);
    }

    /// <summary>The settings template: the configured one, or the settings.json beside the launcher.</summary>
    public string? FindSettingsTemplate(string executable)
    {
        string configured = _options.CurrentValue.Workers.SettingsTemplatePath;
        if (!string.IsNullOrWhiteSpace(configured))
            return Path.GetFullPath(Path.Combine(_environment.ContentRootPath, configured));
        string beside = Path.Combine(Path.GetDirectoryName(executable)!, "settings.json");
        return File.Exists(beside) ? beside : null;
    }

    public string? ResolveCalculix(string executable)
    {
        string configured = _options.CurrentValue.Solver.CalculixExecutable;
        if (string.IsNullOrWhiteSpace(configured)) return null;
        string path = Path.IsPathRooted(configured) ? configured
                                                    : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(executable)!, configured));
        return path;
    }

    /// <summary>The sample models shipped beside the launcher.</summary>
    public string? FindModelsFolder(string executable)
    {
        string folder = Path.Combine(Path.GetDirectoryName(executable)!, "Models");
        return Directory.Exists(folder) ? folder : null;
    }
}
