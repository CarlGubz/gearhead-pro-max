// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Claims;
using GearheadMechPro.Web.Sessions;
using GearheadMechPro.Web.Workers;

namespace GearheadMechPro.Web.Api;

/// <summary>
/// /mcp/{session}: the automation server (MCP endpoint) of a session, reachable over the network. The worker's
/// own endpoint listens on 127.0.0.1 only and wants a token the host keeps; this route adds the sign-in of the
/// server (an API key, for an agent) and the ownership check, and forwards the JSON-RPC body unchanged - every
/// tool of the desktop automation server works as it does on the desktop, against the session the user sees in
/// the browser.
/// </summary>
public static class McpProxyEndpoints
{
    private const int MaxBodyBytes = 16 * 1024 * 1024;

    public static void MapMcpProxyEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/mcp/{id}", async (string id, HttpContext http, ClaimsPrincipal user, SessionManager sessions,
                                        CancellationToken cancellationToken) =>
        {
            // JSON only: a page of another site can post text or a form without asking first, but not JSON, so this
            // keeps a browser from being used against a server that signs nobody in (Authentication:Mode None)
            if (!(http.Request.ContentType ?? "").StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            WebSession session = sessions.Get(id, user);
            McpWorkerClient client = sessions.RequireClient(session);
            session.Touch();
            if (http.Request.ContentLength > MaxBodyBytes) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
            Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature? limit =
                http.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
            if (limit != null && !limit.IsReadOnly) limit.MaxRequestBodySize = MaxBodyBytes;
            using StreamReader reader = new(http.Request.Body);
            string body = await reader.ReadToEndAsync(cancellationToken);
            (int status, string answer, string contentType) = await client.ForwardAsync(body, TimeSpan.FromMinutes(11), cancellationToken);
            if (status == StatusCodes.Status202Accepted && answer.Length == 0) return Results.StatusCode(status);
            return Results.Content(answer, contentType, System.Text.Encoding.UTF8, status);
        });

        // The streamable HTTP transport may open a GET stream for server messages; this server sends none
        app.MapGet("/mcp/{id}", () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed));
        app.MapDelete("/mcp/{id}", () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed));
    }
}
