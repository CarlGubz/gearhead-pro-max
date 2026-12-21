// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Claims;
using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Storage;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Api;

/// <summary>/api/files: the user's workspace - upload, download, folders, rename, delete.</summary>
public static class FileEndpoints
{
    public static void MapFileEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/files");
        FileExtensionContentTypeProvider contentTypes = new();

        group.MapGet("/", (string? path, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string full = store.Resolve(owner, path);
            return Results.Ok(new
            {
                path = store.ToRelative(owner, full),
                entries = store.List(owner, path)
            });
        });

        group.MapGet("/usage", (ClaimsPrincipal user, WorkspaceStore store, IOptionsMonitor<GearheadWebOptions> options) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            return Results.Ok(new
            {
                usedBytes = store.GetUsedBytes(owner),
                quotaBytes = options.CurrentValue.Storage.QuotaMegabytes * 1024 * 1024,
                maxUploadBytes = options.CurrentValue.Storage.MaxUploadMegabytes * 1024 * 1024
            });
        });

        group.MapGet("/download", (string path, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string full = store.Resolve(owner, path);
            if (!File.Exists(full)) return Results.NotFound(new { error = "The file does not exist." });
            if (!contentTypes.TryGetContentType(full, out string? contentType)) contentType = "application/octet-stream";
            FileStream stream = new(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return Results.File(stream, contentType, Path.GetFileName(full), enableRangeProcessing: true);
        });

        // A text file shown in the browser (an .inp, a .dat, a .py, a log), at most 5 MB of it
        group.MapGet("/text", async (string path, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string full = store.Resolve(owner, path);
            if (!File.Exists(full)) return Results.NotFound(new { error = "The file does not exist." });
            const int limit = 5 * 1024 * 1024;
            await using FileStream stream = new(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            byte[] buffer = new byte[Math.Min(limit, stream.Length)];
            int read = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false);
            return Results.Ok(new
            {
                path = store.ToRelative(owner, full),
                text = System.Text.Encoding.UTF8.GetString(buffer, 0, read),
                truncated = stream.Length > limit
            });
        });

        group.MapPut("/text", async (TextFileRequest request, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string full = store.Resolve(owner, request.Path);
            if (Directory.Exists(full)) return Results.BadRequest(new { error = "The path is a folder." });
            store.EnsureQuota(owner, request.Text.Length);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, request.Text);
            return Results.Ok(new { path = store.ToRelative(owner, full) });
        });

        group.MapPost("/upload", async (string? path, HttpRequest request, ClaimsPrincipal user, WorkspaceStore store,
                                        IOptionsMonitor<GearheadWebOptions> options) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            if (!request.HasFormContentType) return Results.BadRequest(new { error = "Send the files as multipart/form-data." });
            IFormCollection form = await request.ReadFormAsync();
            long maxBytes = options.CurrentValue.Storage.MaxUploadMegabytes * 1024 * 1024;
            string folder = store.Resolve(owner, path);
            Directory.CreateDirectory(folder);
            List<string> written = new();
            foreach (IFormFile file in form.Files)
            {
                if (file.Length > maxBytes)
                    return Results.BadRequest(new { error = file.FileName + " is larger than the upload limit." });
                store.EnsureQuota(owner, file.Length);
                string name = Path.GetFileName(file.FileName.Replace('\\', '/'));
                string relative = string.IsNullOrEmpty(path) ? name : path.TrimEnd('/') + "/" + name;
                string target = store.Resolve(owner, relative);
                await using FileStream stream = new(target, FileMode.Create, FileAccess.Write, FileShare.None);
                await file.CopyToAsync(stream);
                written.Add(store.ToRelative(owner, target));
            }
            return Results.Ok(new { files = written });
        }).DisableAntiforgery();

        group.MapPost("/folder", (PathRequest request, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string full = store.Resolve(owner, request.Path);
            Directory.CreateDirectory(full);
            return Results.Ok(new { path = store.ToRelative(owner, full) });
        });

        group.MapPost("/move", (MoveRequest request, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string from = store.Resolve(owner, request.From);
            string to = store.Resolve(owner, request.To);
            if (from == store.GetWorkspace(owner)) return Results.BadRequest(new { error = "The workspace itself cannot be moved." });
            if (File.Exists(to) || Directory.Exists(to)) return Results.Conflict(new { error = "The target already exists." });
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            if (Directory.Exists(from)) Directory.Move(from, to);
            else if (File.Exists(from)) File.Move(from, to);
            else return Results.NotFound(new { error = "The source does not exist." });
            return Results.Ok(new { path = store.ToRelative(owner, to) });
        });

        group.MapPost("/copy", (MoveRequest request, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string from = store.Resolve(owner, request.From);
            string to = store.Resolve(owner, request.To);
            if (!File.Exists(from)) return Results.NotFound(new { error = "Only a file can be copied." });
            if (File.Exists(to) || Directory.Exists(to)) return Results.Conflict(new { error = "The target already exists." });
            store.EnsureQuota(owner, new FileInfo(from).Length);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(from, to);
            return Results.Ok(new { path = store.ToRelative(owner, to) });
        });

        group.MapDelete("/", (string path, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            string full = store.Resolve(owner, path);
            if (full == store.GetWorkspace(owner)) return Results.BadRequest(new { error = "The workspace itself cannot be deleted." });
            if (Directory.Exists(full)) Directory.Delete(full, recursive: true);
            else if (File.Exists(full)) File.Delete(full);
            else return Results.NotFound(new { error = "The path does not exist." });
            return Results.NoContent();
        });
    }
}

public sealed record PathRequest(string Path);
public sealed record MoveRequest(string From, string To);
public sealed record TextFileRequest(string Path, string Text);
