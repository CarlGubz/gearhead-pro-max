// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Globalization;
using System.Security.Claims;
using System.Text.Json.Nodes;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Sessions;
using GearheadMechPro.Web.Storage;
using GearheadMechPro.Web.Workers;

namespace GearheadMechPro.Web.Api;

/// <summary>
/// /api/sessions: start and stop sessions, and everything the browser asks a session's worker - the tools of
/// its automation server (Python, the API description, the history, the analyses), the viewport, the model tree
/// and the file commands.
/// </summary>
public static class SessionEndpoints
{
    /// <summary>The tools of the worker the browser may call directly.</summary>
    private static readonly HashSet<string> AllowedTools = new(StringComparer.Ordinal)
    {
        "get_guide", "get_status", "describe_api", "read_model", "read_topology", "eval_expression", "run_python",
        "get_call", "cancel_call", "get_history", "run_job", "get_job", "screenshot", "web_app"
    };

    /// <summary>The file commands: what they run, and whether the file must exist.</summary>
    private static readonly Dictionary<string, (string Template, bool MustExist)> FileCommands = new(StringComparer.Ordinal)
    {
        ["open"] = ("pmx.open({0}, discard_changes={1})", true),
        ["import"] = ("pmx.import_file({0})", true),
        ["import_materials"] = ("pmx.import_file({0}, only_materials=True)", true),
        ["save"] = ("pmx.save({0})", false),
        ["export_calculix"] = ("pmx.export_to_calculix({0})", false),
        ["export_abaqus"] = ("pmx.export_to_abaqus({0})", false),
        ["export_3mf"] = ("pmx.export_to_3mf({0})", false),
        ["export_model"] = ("pmx.export_model({0})", false),
        ["open_results"] = ("pmx.results.open({0})", true),
        ["update_nodal_coordinates"] = ("pmx.model.mesh.update_nodal_coordinates_from_file({0})", true)
    };

    public static void MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/sessions");

        group.MapGet("/", (ClaimsPrincipal user, SessionManager sessions) =>
            Results.Ok(sessions.List(user).Select(s => s.ToSummary())));

        group.MapPost("/", async (ClaimsPrincipal user, SessionManager sessions, CreateSessionRequest? request,
                                  CancellationToken cancellationToken) =>
        {
            WebSession session = await sessions.CreateAsync(user, request?.Name, cancellationToken);
            return Results.Ok(session.ToSummary());
        });

        group.MapGet("/{id}", (string id, ClaimsPrincipal user, SessionManager sessions) =>
            Results.Ok(sessions.Get(id, user).ToSummary()));

        group.MapPatch("/{id}", (string id, ClaimsPrincipal user, SessionManager sessions, CreateSessionRequest request) =>
        {
            WebSession session = sessions.Get(id, user);
            if (!string.IsNullOrWhiteSpace(request.Name)) session.Name = request.Name.Trim();
            return Results.Ok(session.ToSummary());
        });

        group.MapDelete("/{id}", async (string id, ClaimsPrincipal user, SessionManager sessions) =>
        {
            await sessions.RemoveAsync(sessions.Get(id, user));
            return Results.NoContent();
        });

        // Any tool of the worker, with its own arguments
        group.MapPost("/{id}/tools/{tool}", async (string id, string tool, ClaimsPrincipal user, SessionManager sessions,
                                                   JsonObject? arguments, CancellationToken cancellationToken) =>
        {
            if (!AllowedTools.Contains(tool))
                return Results.BadRequest(new { error = "The tool " + tool + " is not available here." });
            WebSession session = sessions.Get(id, user);
            ToolResult result = await sessions.CallAsync(session, tool, arguments, WaitFor(arguments), cancellationToken);
            return Results.Ok(result.ToResponse());
        });

        // The model tree of the three views, as the desktop shows it
        group.MapGet("/{id}/tree", async (string id, ClaimsPrincipal user, SessionManager sessions,
                                          CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            return await RunScriptAsync(sessions, session, WebScripts.Tree, cancellationToken);
        });

        // The values of one item, for the property panel
        group.MapPost("/{id}/inspect", async (string id, ClaimsPrincipal user, SessionManager sessions,
                                              InspectRequest request, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Path) || !request.Path.StartsWith("pmx", StringComparison.Ordinal))
                return Results.BadRequest(new { error = "The path must start at pmx." });
            WebSession session = sessions.Get(id, user);
            string[] members = (request.Members ?? new List<string>())
                .Where(m => m.Length > 0 && m.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')).Take(100).ToArray();
            return await RunScriptAsync(sessions, session, WebScripts.Inspect(request.Path, members), cancellationToken);
        });

        // The viewport: the camera moved as the browser's mouse moved it, and the picture of it
        group.MapPost("/{id}/render", async (string id, ClaimsPrincipal user, SessionManager sessions, HttpContext http,
                                             JsonObject? request, CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            JsonObject arguments = Pick(request, "width", "height", "right_overlay", "camera", "orientation",
                                        "zoom_to_fit", "azimuth", "elevation", "roll", "pan_x", "pan_y", "zoom", "zoom_x", "zoom_y",
                                        "transparent_background");
            arguments["action"] = "render";
            bool image = request?["render"]?.GetValue<bool>() ?? true;
            arguments["render"] = image;
            string? fileName = null;
            if (image)
            {
                fileName = Path.Combine(session.Worker?.TempDirectory ?? session.SessionDirectory,
                                        "render-" + Guid.NewGuid().ToString("N") + ".png");
                arguments["file_name"] = fileName;
            }
            await session.RenderGate.WaitAsync(cancellationToken);
            try
            {
                ToolResult result = await sessions.CallAsync(session, "web_app", arguments, TimeSpan.FromSeconds(60),
                                                             cancellationToken);
                if (result.IsError) return Results.Json(result.ToResponse(), statusCode: StatusCodes.Status409Conflict);
                JsonNode? json = result.Json;
                http.Response.Headers["X-Viewport-Width"] = json?["width"]?.ToString() ?? "";
                http.Response.Headers["X-Viewport-Height"] = json?["height"]?.ToString() ?? "";
                http.Response.Headers["X-Camera"] = json?["camera"]?.ToJsonString() ?? "null";
                http.Response.Headers.CacheControl = "no-store";
                if (fileName == null || !File.Exists(fileName)) return Results.Ok(json);
                byte[] bytes = await File.ReadAllBytesAsync(fileName, cancellationToken);
                TryDelete(fileName);
                return Results.File(bytes, "image/png");
            }
            finally
            {
                session.RenderGate.Release();
            }
        });

        // A pick at a pixel of the viewport (or the frustum of a box), for a selection
        group.MapPost("/{id}/pick", async (string id, ClaimsPrincipal user, SessionManager sessions, JsonObject request,
                                           CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            JsonObject arguments = Pick(request, "x", "y", "x2", "y2");
            arguments["action"] = "pick";
            ToolResult result = await sessions.CallAsync(session, "web_app", arguments, TimeSpan.FromSeconds(60), cancellationToken);
            return Results.Ok(result.ToResponse());
        });

        // Edit - Undo, Redo, Regenerate History
        group.MapPost("/{id}/edit/{action}", async (string id, string action, ClaimsPrincipal user, SessionManager sessions,
                                                    JsonObject? request, CancellationToken cancellationToken) =>
        {
            if (action is not ("undo" or "redo" or "regenerate"))
                return Results.BadRequest(new { error = "Unknown edit action " + action + "." });
            WebSession session = sessions.Get(id, user);
            JsonObject arguments = Pick(request, "regenerate_type");
            arguments["action"] = action;
            ToolResult result = await sessions.CallAsync(session, "web_app", arguments, TimeSpan.FromMinutes(30),
                                                         cancellationToken);
            return Results.Ok(result.ToResponse());
        });

        // The state the header bar shows, and the lines of the output window
        group.MapGet("/{id}/state", async (string id, ClaimsPrincipal user, SessionManager sessions,
                                           CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            ToolResult result = await sessions.CallAsync(session, "web_app", new JsonObject { ["action"] = "state" },
                                                         TimeSpan.FromSeconds(30), cancellationToken);
            return Results.Ok(result.ToResponse());
        });

        group.MapGet("/{id}/output", async (string id, long? since, ClaimsPrincipal user, SessionManager sessions,
                                            CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            JsonObject arguments = new() { ["action"] = "output", ["since"] = Math.Max(0, since ?? 0), ["max_lines"] = 1000 };
            ToolResult result = await sessions.CallAsync(session, "web_app", arguments, TimeSpan.FromSeconds(30), cancellationToken);
            return Results.Ok(result.ToResponse());
        });

        // File - Open, Import, Save, Export...: a workspace path in, the Python call out
        group.MapPost("/{id}/files/{command}", async (string id, string command, ClaimsPrincipal user,
                                                      SessionManager sessions, WorkspaceStore store, FileCommandRequest request,
                                                      CancellationToken cancellationToken) =>
        {
            if (!FileCommands.TryGetValue(command, out (string Template, bool MustExist) definition))
                return Results.BadRequest(new { error = "Unknown file command " + command + "." });
            WebSession session = sessions.Get(id, user);
            string owner = UserIdentity.RequireUserName(user);
            string fullPath = store.Resolve(owner, request.Path);
            if (definition.MustExist && !File.Exists(fullPath))
                return Results.NotFound(new { error = "The file " + request.Path + " does not exist." });
            if (!definition.MustExist) Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            string source = string.Format(CultureInfo.InvariantCulture, definition.Template, PythonLiteral.String(fullPath),
                                          PythonLiteral.Bool(request.DiscardChanges));
            JsonObject arguments = new() { ["source"] = source, ["timeout"] = 600 };
            ToolResult result = await sessions.CallAsync(session, "run_python", arguments, TimeSpan.FromSeconds(630),
                                                         cancellationToken);
            JsonObject response = result.ToResponse();
            response["path"] = store.ToRelative(owner, fullPath);
            return Results.Ok(response);
        });

        // A picture of the viewport to keep, as the capture dialog makes it
        group.MapGet("/{id}/capture", async (string id, int? magnification, bool? transparent, ClaimsPrincipal user,
                                             SessionManager sessions, CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            string fileName = Path.Combine(session.Worker?.TempDirectory ?? session.SessionDirectory,
                                           "capture-" + Guid.NewGuid().ToString("N") + ".png");
            JsonObject arguments = new()
            {
                ["file_name"] = fileName,
                ["magnification"] = Math.Clamp(magnification ?? 1, 1, 4),
                ["transparent_background"] = transparent ?? false
            };
            ToolResult result = await sessions.CallAsync(session, "screenshot", arguments, TimeSpan.FromSeconds(120),
                                                         cancellationToken);
            if (result.IsError || !File.Exists(fileName)) return Results.Json(result.ToResponse(), statusCode: StatusCodes.Status409Conflict);
            byte[] bytes = await File.ReadAllBytesAsync(fileName, cancellationToken);
            TryDelete(fileName);
            return Results.File(bytes, "image/png", "viewport-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png");
        });

        // File - Export - Python session journal
        group.MapGet("/{id}/journal", async (string id, ClaimsPrincipal user, SessionManager sessions,
                                             CancellationToken cancellationToken) =>
        {
            WebSession session = sessions.Get(id, user);
            string fileName = Path.Combine(session.Worker?.TempDirectory ?? session.SessionDirectory,
                                           "journal-" + Guid.NewGuid().ToString("N") + ".py");
            JsonObject arguments = new() { ["include_journal"] = true, ["journal_file"] = fileName, ["limit"] = 0 };
            ToolResult result = await sessions.CallAsync(session, "get_history", arguments, TimeSpan.FromSeconds(120),
                                                         cancellationToken);
            if (result.IsError || !File.Exists(fileName)) return Results.Json(result.ToResponse(), statusCode: StatusCodes.Status409Conflict);
            byte[] bytes = await File.ReadAllBytesAsync(fileName, cancellationToken);
            TryDelete(fileName);
            return Results.File(bytes, "text/x-python", "session_journal.py");
        });

        // The output of the worker process (diagnostics)
        group.MapGet("/{id}/log", (string id, ClaimsPrincipal user, SessionManager sessions) =>
        {
            WebSession session = sessions.Get(id, user);
            string path = Path.Combine(session.SessionDirectory, "worker.log");
            if (!File.Exists(path)) return Results.NotFound(new { error = "The session has no log." });
            FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return Results.Stream(stream, "text/plain; charset=utf-8");
        });

        // How an MCP client (Claude Desktop, Claude Code...) reaches this session through the /mcp proxy
        group.MapGet("/{id}/mcp-config", (string id, ClaimsPrincipal user, SessionManager sessions, HttpRequest request) =>
        {
            WebSession session = sessions.Get(id, user);
            string url = request.Scheme + "://" + request.Host + request.PathBase + "/mcp/" + session.Id;
            return Results.Ok(new
            {
                url,
                note = "Send an API key of yours as 'Authorization: Bearer ghk_...'. Keys are configured by the administrator.",
                claudeCode = "claude mcp add --transport http gearheadmechpro " + url + " --header \"Authorization: Bearer <api key>\"",
                mcpServers = new Dictionary<string, object>
                {
                    ["gearheadmechpro"] = new { type = "http", url, headers = new { Authorization = "Bearer <api key>" } }
                }
            });
        });
    }

    private static async Task<IResult> RunScriptAsync(SessionManager sessions, WebSession session, string source,
                                                      CancellationToken cancellationToken)
    {
        JsonObject arguments = new() { ["source"] = source, ["timeout"] = 120 };
        ToolResult result = await sessions.CallAsync(session, "run_python", arguments, TimeSpan.FromSeconds(150), cancellationToken);
        if (result.Json?["running"]?.GetValue<bool>() == true)
            return Results.Json(new { error = "The session is busy.", busy = true }, statusCode: StatusCodes.Status409Conflict);
        string output = result.Json?["output"]?.GetValue<string>() ?? "";
        bool failed = result.IsError || (result.Json?["failed"]?.GetValue<bool>() ?? false);
        if (failed)
        {
            string error = result.Json?["error"]?.GetValue<string>() ?? result.Text;
            return Results.Json(new { error }, statusCode: StatusCodes.Status409Conflict);
        }
        string line = output.Trim().Split('\n').LastOrDefault() ?? "{}";
        return Results.Text(line, "application/json");
    }

    /// <summary>How long to wait for a tool: the timeout the call names (the worker answers then) and some.</summary>
    private static TimeSpan WaitFor(JsonObject? arguments)
    {
        int seconds = 150;
        if (arguments?["timeout"] is JsonValue value && value.TryGetValue(out double timeout))
            seconds = (int)Math.Clamp(timeout, 0, 600) + 30;
        return TimeSpan.FromSeconds(seconds);
    }

    private static JsonObject Pick(JsonObject? source, params string[] names)
    {
        JsonObject target = new();
        if (source == null) return target;
        foreach (string name in names)
        {
            if (source.TryGetPropertyValue(name, out JsonNode? value) && value != null) target[name] = value.DeepClone();
        }
        return target;
    }

    private static void TryDelete(string fileName)
    {
        try { File.Delete(fileName); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

public sealed record CreateSessionRequest(string? Name);
public sealed record InspectRequest(string Path, List<string>? Members);
public sealed record FileCommandRequest(string Path, bool DiscardChanges = false);
