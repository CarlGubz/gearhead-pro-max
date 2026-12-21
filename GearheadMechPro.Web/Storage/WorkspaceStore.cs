// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Security;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Storage;

public sealed record WorkspaceEntry(string Name, string Path, bool IsDirectory, long Size, DateTime ModifiedUtc);

/// <summary>A path that leaves the workspace, or a name that is not allowed.</summary>
public sealed class WorkspacePathException : Exception
{
    public WorkspacePathException(string message) : base(message) { }
}

/// <summary>
/// The files of the users. Every user has a workspace folder of their own - the work directory of their sessions,
/// where they upload CAD files and models, and where the analyses write their results - and every path the
/// browser names is relative to it and resolved so it can never leave it.
/// </summary>
public sealed class WorkspaceStore
{
    private readonly IOptionsMonitor<GearheadWebOptions> _options;
    private readonly IWebHostEnvironment _environment;

    public WorkspaceStore(IOptionsMonitor<GearheadWebOptions> options, IWebHostEnvironment environment)
    {
        _options = options;
        _environment = environment;
    }

    public string DataRoot
    {
        get
        {
            string root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, _options.CurrentValue.Storage.DataRoot));
            Directory.CreateDirectory(root);
            return root;
        }
    }

    public string GetUserRoot(string userName)
    {
        string root = Path.Combine(DataRoot, "users", UserIdentity.ToFolderName(userName));
        Directory.CreateDirectory(root);
        return root;
    }

    /// <summary>The files of the user: the work directory of every session of theirs.</summary>
    public string GetWorkspace(string userName)
    {
        string workspace = Path.Combine(GetUserRoot(userName), "files");
        Directory.CreateDirectory(workspace);
        return workspace;
    }

    /// <summary>The user's own settings for new sessions (a subset of the sections of settings.json).</summary>
    public string GetUserSettingsPath(string userName) => Path.Combine(GetUserRoot(userName), "settings.json");

    public string GetSessionsRoot()
    {
        string root = Path.Combine(DataRoot, "sessions");
        Directory.CreateDirectory(root);
        return root;
    }

    /// <summary>Resolves a path relative to the workspace, refusing anything that would leave it.</summary>
    public string Resolve(string userName, string? relativePath)
    {
        string workspace = GetWorkspace(userName);
        string relative = (relativePath ?? "").Replace('\\', '/').Trim();
        while (relative.StartsWith('/')) relative = relative.Substring(1);
        if (relative.Length == 0) return workspace;
        foreach (string segment in relative.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == "." || segment == "..")
                throw new WorkspacePathException("A path may not contain '.' or '..' segments.");
            if (segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || segment.EndsWith('.') || segment.EndsWith(' '))
                throw new WorkspacePathException("'" + segment + "' is not a valid file or folder name.");
            if (segment.Contains(':'))
                throw new WorkspacePathException("A path may not name a stream or a drive.");
        }
        string full = Path.GetFullPath(Path.Combine(workspace, relative));
        string prefix = workspace.EndsWith(Path.DirectorySeparatorChar) ? workspace : workspace + Path.DirectorySeparatorChar;
        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && !string.Equals(full, workspace, StringComparison.OrdinalIgnoreCase))
            throw new WorkspacePathException("The path leaves the workspace.");
        return full;
    }

    /// <summary>The workspace relative form of a full path inside the workspace, with '/' separators.</summary>
    public string ToRelative(string userName, string fullPath)
    {
        string workspace = GetWorkspace(userName);
        string relative = Path.GetRelativePath(workspace, fullPath);
        if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)) return "";
        return relative == "." ? "" : relative.Replace('\\', '/');
    }

    public IReadOnlyList<WorkspaceEntry> List(string userName, string? relativePath)
    {
        string directory = Resolve(userName, relativePath);
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException("The folder does not exist.");
        DirectoryInfo info = new(directory);
        List<WorkspaceEntry> entries = new();
        foreach (DirectoryInfo sub in info.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
        {
            if ((sub.Attributes & FileAttributes.Hidden) != 0) continue;
            entries.Add(new WorkspaceEntry(sub.Name, ToRelative(userName, sub.FullName), true, 0, sub.LastWriteTimeUtc));
        }
        foreach (FileInfo file in info.EnumerateFiles().OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
        {
            if ((file.Attributes & FileAttributes.Hidden) != 0) continue;
            entries.Add(new WorkspaceEntry(file.Name, ToRelative(userName, file.FullName), false, file.Length, file.LastWriteTimeUtc));
        }
        return entries;
    }

    public long GetUsedBytes(string userName)
    {
        string workspace = GetWorkspace(userName);
        return new DirectoryInfo(workspace).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
    }

    public void EnsureQuota(string userName, long additionalBytes)
    {
        long quota = _options.CurrentValue.Storage.QuotaMegabytes;
        if (quota <= 0) return;
        if (GetUsedBytes(userName) + additionalBytes > quota * 1024 * 1024)
            throw new WorkspacePathException("The upload would exceed the storage quota of " + quota + " MB.");
    }

    /// <summary>Copies the sample models into a new workspace, once.</summary>
    public void ProvisionSamples(string userName, string? modelsFolder)
    {
        if (!_options.CurrentValue.Storage.ProvisionSampleModels || modelsFolder == null) return;
        string marker = Path.Combine(GetUserRoot(userName), ".samples-provisioned");
        if (File.Exists(marker)) return;
        string target = Path.Combine(GetWorkspace(userName), "Models");
        Directory.CreateDirectory(target);
        foreach (string file in Directory.EnumerateFiles(modelsFolder))
        {
            string destination = Path.Combine(target, Path.GetFileName(file));
            if (!File.Exists(destination)) File.Copy(file, destination);
        }
        File.WriteAllText(marker, DateTime.UtcNow.ToString("o"));
    }
}
