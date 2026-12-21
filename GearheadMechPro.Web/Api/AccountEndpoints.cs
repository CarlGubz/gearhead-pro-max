// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Storage;
using GearheadMechPro.Web.Workers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Api;

/// <summary>Sign-in, sign-out, who the user is, the user's settings and the server information.</summary>
public static class AccountEndpoints
{
    // The settings sections a user may set for their own sessions (Tools - Settings of the desktop). The automation
    // and solver executables are the server's: the web host writes them for every session
    private static readonly HashSet<string> UserSettingsSections = new(StringComparer.Ordinal)
    {
        "General", "Navigation", "Graphics", "Widgets", "Colors", "Geometry and meshing", "Pre-processing",
        "Post-processing", "Annotations", "Solver"
    };

    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", (ClaimsPrincipal user, IOptionsMonitor<AuthOptions> auth) => Results.Ok(new
        {
            userName = UserIdentity.GetUserName(user),
            displayName = auth.CurrentValue.Users.FirstOrDefault(u => string.Equals(u.UserName, UserIdentity.GetUserName(user),
                              StringComparison.OrdinalIgnoreCase))?.DisplayName ?? UserIdentity.GetUserName(user),
            isAdministrator = UserIdentity.IsAdministrator(user),
            authMode = auth.CurrentValue.Mode.ToString(),
            canSignOut = auth.CurrentValue.Mode is AuthMode.Local or AuthMode.OpenIdConnect
        }));

        app.MapGet("/api/info", (IOptionsMonitor<AuthOptions> auth, IOptionsMonitor<GearheadWebOptions> options,
                                 WorkerLocator locator) =>
        {
            string? executable = locator.FindExecutable(out _);
            return Results.Ok(new
            {
                product = "Gearhead Mech Pro Web",
                version = typeof(AccountEndpoints).Assembly.GetName().Version?.ToString(),
                authMode = auth.CurrentValue.Mode.ToString(),
                workerFound = executable != null,
                readOnly = options.CurrentValue.Workers.ReadOnly,
                maxUploadBytes = options.CurrentValue.Storage.MaxUploadMegabytes * 1024 * 1024
            });
        }).AllowAnonymous();

        app.MapPost("/api/account/login", async (LoginRequest request, HttpContext http, IOptionsMonitor<AuthOptions> auth,
                                                 ILoggerFactory loggers) =>
        {
            ILogger logger = loggers.CreateLogger("GearheadMechPro.Web.Account");
            if (auth.CurrentValue.Mode != AuthMode.Local)
                return Results.BadRequest(new { error = "Sign-in with a password is not enabled on this server." });
            LocalUser? match = auth.CurrentValue.Users.FirstOrDefault(u =>
                string.Equals(u.UserName, request.UserName?.Trim(), StringComparison.OrdinalIgnoreCase));
            // The hash is computed for an unknown user too, so the answer takes as long either way
            bool valid = SecretHasher.VerifyPassword(request.Password ?? "",
                                                     match?.PasswordHash ?? "PBKDF2-SHA256$210000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
            if (match == null || !valid)
            {
                logger.LogWarning("A sign-in as {User} failed.", request.UserName);
                await Task.Delay(Random.Shared.Next(200, 600));
                return Results.Json(new { error = "The user name or the password is wrong." }, statusCode: StatusCodes.Status401Unauthorized);
            }
            List<Claim> claims = new() { new Claim(ClaimTypes.Name, match.UserName) };
            claims.AddRange(match.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
            ClaimsIdentity identity = new(claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                                   new AuthenticationProperties { IsPersistent = request.RememberMe });
            logger.LogInformation("{User} signed in.", match.UserName);
            return Results.Ok(new { userName = match.UserName });
        }).AllowAnonymous();

        app.MapPost("/api/account/logout", async (HttpContext http, IOptionsMonitor<AuthOptions> auth) =>
        {
            if (auth.CurrentValue.Mode is AuthMode.Local or AuthMode.OpenIdConnect)
                await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Ok(new { signedOut = true });
        });

        // OpenID Connect: the browser is sent to the identity provider and back
        app.MapGet("/account/login", (string? returnUrl, IOptionsMonitor<AuthOptions> auth) =>
        {
            if (auth.CurrentValue.Mode != AuthMode.OpenIdConnect) return Results.Redirect("/login.html");
            string target = returnUrl != null && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") ? returnUrl : "/";
            return Results.Challenge(new AuthenticationProperties { RedirectUri = target },
                                     new[] { OpenIdConnectDefaults.AuthenticationScheme });
        }).AllowAnonymous();

        app.MapGet("/account/logout", async (HttpContext http, IOptionsMonitor<AuthOptions> auth) =>
        {
            if (auth.CurrentValue.Mode == AuthMode.OpenIdConnect)
            {
                await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.SignOut(new AuthenticationProperties { RedirectUri = "/" },
                                       new[] { OpenIdConnectDefaults.AuthenticationScheme });
            }
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login.html");
        });

        // Tools - Settings: the sections of settings.json the user's new sessions start with
        app.MapGet("/api/settings", (ClaimsPrincipal user, WorkspaceStore store, WorkerLocator locator) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            JsonObject effective = new();
            string? executable = locator.FindExecutable(out _);
            if (executable != null) effective = WorkerSettingsWriter.LoadTemplate(locator.FindSettingsTemplate(executable));
            JsonObject mine = LoadUserSettings(store, owner);
            WorkerSettingsWriter.Merge(effective, mine);
            JsonObject visible = new();
            foreach (KeyValuePair<string, JsonNode?> section in effective)
            {
                if (UserSettingsSections.Contains(section.Key)) visible[section.Key] = section.Value?.DeepClone();
            }
            return Results.Ok(new { settings = visible, overrides = mine, sections = UserSettingsSections });
        });

        app.MapPut("/api/settings", (JsonObject overrides, ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string owner = UserIdentity.RequireUserName(user);
            JsonObject clean = new();
            foreach (KeyValuePair<string, JsonNode?> section in overrides)
            {
                if (!UserSettingsSections.Contains(section.Key) || section.Value is not JsonObject values) continue;
                JsonObject copy = (JsonObject)values.DeepClone();
                if (section.Key == "Solver")
                {
                    // The server decides where CalculiX is and where the work directory is
                    foreach (string key in new[] { "calculixExe", "workDirectory", "usePmxFolderAsWorkDirectory", "abaqusExe", "femasterExe" })
                        copy.Remove(key);
                }
                clean[section.Key] = copy;
            }
            File.WriteAllText(store.GetUserSettingsPath(owner), clean.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return Results.Ok(new { saved = true, appliesTo = "sessions started from now on" });
        });

        app.MapDelete("/api/settings", (ClaimsPrincipal user, WorkspaceStore store) =>
        {
            string path = store.GetUserSettingsPath(UserIdentity.RequireUserName(user));
            if (File.Exists(path)) File.Delete(path);
            return Results.NoContent();
        });
    }

    private static JsonObject LoadUserSettings(WorkspaceStore store, string owner)
    {
        string path = store.GetUserSettingsPath(owner);
        if (!File.Exists(path)) return new JsonObject();
        try
        {
            return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }
}

public sealed record LoginRequest(string? UserName, string? Password, bool RememberMe = false);
