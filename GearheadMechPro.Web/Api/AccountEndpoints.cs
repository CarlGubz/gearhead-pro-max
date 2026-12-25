// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using GearheadMechPro.Accounts;
using GearheadMechPro.Web.Accounts;
using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Storage;
using GearheadMechPro.Web.Workers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Api;

/// <summary>Sign-in, registration, sign-out, who the user is, the user's settings and the server information.</summary>
public static class AccountEndpoints
{
    /// <summary>The rate limit of the endpoints that take a password, see Program.cs.</summary>
    public const string SignInRateLimit = "sign-in";
    // What the account menu shows beside the user name, which is the email for an account
    private const string FullNameClaim = "gearhead:full_name";
    private const string AccountStatusClaim = "gearhead:account_status";

    // The settings sections a user may set for their own sessions (Tools - Settings of the desktop). The automation
    // and solver executables are the server's: the web host writes them for every session
    private static readonly HashSet<string> UserSettingsSections = new(StringComparer.Ordinal)
    {
        "General", "Navigation", "Graphics", "Widgets", "Colors", "Geometry and meshing", "Pre-processing",
        "Post-processing", "Annotations", "Solver"
    };

    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me", (ClaimsPrincipal user, IOptionsMonitor<AuthOptions> auth) =>
        {
            string userName = UserIdentity.GetUserName(user) ?? "";
            LocalUser? configured = auth.CurrentValue.Users.FirstOrDefault(u =>
                string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));
            string displayName = FirstText(user.FindFirst(FullNameClaim)?.Value, configured?.DisplayName, userName);
            string email = FirstText(user.FindFirst("email")?.Value, userName.Contains('@') ? userName : "");
            return Results.Ok(new
            {
                userName,
                displayName,
                email,
                initials = new AccountInfo(userName, displayName, email).Initials,
                accountStatus = user.FindFirst(AccountStatusClaim)?.Value ?? GetStatusText(auth.CurrentValue.Mode),
                isAdministrator = UserIdentity.IsAdministrator(user),
                authMode = auth.CurrentValue.Mode.ToString(),
                canSignOut = auth.CurrentValue.Mode is AuthMode.Local or AuthMode.OpenIdConnect
            });
        });

        app.MapGet("/api/info", (IOptionsMonitor<AuthOptions> auth, IOptionsMonitor<GearheadWebOptions> options,
                                 WebAccountService accounts, WorkerLocator locator) =>
        {
            string? executable = locator.FindExecutable(out _);
            return Results.Ok(new
            {
                product = "Gearhead Mech Pro Web",
                version = typeof(AccountEndpoints).Assembly.GetName().Version?.ToString(3),
                authMode = auth.CurrentValue.Mode.ToString(),
                registrationEnabled = accounts.IsRegistrationEnabled,
                onlineAccounts = accounts.IsOnline,
                minPasswordLength = LocalAccountStore.MinPasswordLength,
                workerFound = executable != null,
                readOnly = options.CurrentValue.Workers.ReadOnly,
                maxUploadBytes = options.CurrentValue.Storage.MaxUploadMegabytes * 1024 * 1024
            });
        }).AllowAnonymous();

        // A user of the configuration first, by user name; any other email is an account (Supabase or accounts.json)
        app.MapPost("/api/account/login", async (LoginRequest request, HttpContext http, IOptionsMonitor<AuthOptions> auth,
                                                 WebAccountService accounts, ILoggerFactory loggers) =>
        {
            ILogger logger = loggers.CreateLogger("GearheadMechPro.Web.Account");
            if (auth.CurrentValue.Mode != AuthMode.Local)
                return Results.BadRequest(new { error = "Sign-in with a password is not enabled on this server." });
            LocalUser? match = auth.CurrentValue.Users.FirstOrDefault(u =>
                string.Equals(u.UserName, request.UserName?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match == null && LocalAccountStore.ValidateEmail(request.UserName) == null)
            {
                AccountResult result = await accounts.SignInAsync(request.UserName, request.Password, http.RequestAborted);
                if (result.Success)
                {
                    await SignInAccountAsync(http, result.Account, request.RememberMe);
                    logger.LogInformation("{User} signed in ({Status}).", result.Account.Email, WebAccountService.GetStatusText(result.Account));
                    return Results.Ok(new { userName = result.Account.Email });
                }
                logger.LogWarning("A sign-in as {User} failed: {Error}", request.UserName, result.Error);
                return AccountError(result, StatusCodes.Status401Unauthorized);
            }
            // The hash is computed for an unknown user too, so the answer takes as long either way
            bool valid = SecretHasher.VerifyPassword(request.Password ?? "",
                                                     match?.PasswordHash ?? "PBKDF2-SHA256$210000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");
            if (match == null || !valid)
            {
                logger.LogWarning("A sign-in as {User} failed.", request.UserName);
                await Task.Delay(Random.Shared.Next(200, 600));
                return Results.Json(new { error = WebAccountService.InvalidCredentials, field = nameof(AccountField.Password) },
                                    statusCode: StatusCodes.Status401Unauthorized);
            }
            List<Claim> claims = new() { new Claim(ClaimTypes.Name, match.UserName) };
            claims.AddRange(match.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
            ClaimsIdentity identity = new(claims, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                                   new AuthenticationProperties { IsPersistent = request.RememberMe });
            logger.LogInformation("{User} signed in.", match.UserName);
            return Results.Ok(new { userName = match.UserName });
        }).AllowAnonymous().RequireRateLimiting(SignInRateLimit);

        // Create account, when the administrator allows it (Authentication:AllowRegistration)
        app.MapPost("/api/account/register", async (RegisterRequest request, HttpContext http, WebAccountService accounts,
                                                    ILoggerFactory loggers) =>
        {
            ILogger logger = loggers.CreateLogger("GearheadMechPro.Web.Account");
            if (!accounts.IsRegistrationEnabled)
                return Results.Json(new { error = "Creating accounts is switched off on this server. Ask the administrator for one." },
                                    statusCode: StatusCodes.Status403Forbidden);
            AccountResult result = await accounts.SignUpAsync(request.FullName, request.Email, request.Password, http.RequestAborted);
            if (result.Success)
            {
                await SignInAccountAsync(http, result.Account, request.RememberMe);
                logger.LogInformation("The account {User} was created ({Status}).", result.Account.Email, WebAccountService.GetStatusText(result.Account));
                return Results.Ok(new { userName = result.Account.Email });
            }
            // Created, but the email must be confirmed before the first sign-in
            if (result.IsInformation) return Results.Json(new { message = result.Error }, statusCode: StatusCodes.Status202Accepted);
            logger.LogWarning("The registration of {User} failed: {Error}", request.Email, result.Error);
            return AccountError(result, StatusCodes.Status400BadRequest);
        }).AllowAnonymous().RequireRateLimiting(SignInRateLimit);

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

    private static async Task SignInAccountAsync(HttpContext http, AccountInfo account, bool rememberMe)
    {
        // The email is the user name: the workspace of the person is derived from it
        ClaimsIdentity identity = new(new[]
        {
            new Claim(ClaimTypes.Name, account.Email),
            new Claim("email", account.Email),
            new Claim(FullNameClaim, account.FullName ?? account.Email),
            new Claim(AccountStatusClaim, WebAccountService.GetStatusText(account))
        }, CookieAuthenticationDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
        await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                               new AuthenticationProperties { IsPersistent = rememberMe });
    }

    private static IResult AccountError(AccountResult result, int statusCode)
    {
        return Results.Json(new { error = result.Error, field = result.Field.ToString() }, statusCode: statusCode);
    }

    private static string GetStatusText(AuthMode mode) => mode switch
    {
        AuthMode.Windows => "Windows account",
        AuthMode.OpenIdConnect => "Single sign-on account",
        AuthMode.None => "No sign-in on this server",
        _ => "Set up by the administrator"
    };

    private static string FirstText(params string?[] texts) => texts.FirstOrDefault(t => !string.IsNullOrWhiteSpace(t)) ?? "";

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
public sealed record RegisterRequest(string? FullName, string? Email, string? Password, bool RememberMe = false);
