// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Security;

/// <summary>
/// One default scheme that forwards to the one the request needs: an API key when the request carries one, and
/// otherwise the sign-in the configuration chose (none, local accounts, Windows or OpenID Connect).
/// </summary>
public static class AuthenticationSetup
{
    public const string SelectorScheme = "Gearhead";
    public const string ApiKeyScheme = "ApiKey";
    public const string AnonymousScheme = "Anonymous";
    public const string AdminRole = "gearhead-admin";
    public const string CsrfHeader = "X-Gearhead-Request";

    public static void AddGearheadAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        AuthOptions options = configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
        services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));

        string interactiveScheme = options.Mode switch
        {
            AuthMode.None => AnonymousScheme,
            AuthMode.Windows => NegotiateDefaults.AuthenticationScheme,
            _ => CookieAuthenticationDefaults.AuthenticationScheme
        };

        AuthenticationBuilder builder = services.AddAuthentication(o =>
        {
            o.DefaultScheme = SelectorScheme;
            // A challenge goes through the selector as well: an API call is answered 401, and a page is sent to the
            // sign-in page, which for OpenID Connect is /account/login, the challenge of the identity provider
            o.DefaultChallengeScheme = SelectorScheme;
        });

        builder.AddPolicyScheme(SelectorScheme, "Gearhead", o =>
        {
            o.ForwardDefaultSelector = context => HasApiKey(context.Request) ? ApiKeyScheme : interactiveScheme;
        });
        builder.AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(ApiKeyScheme, null);

        switch (options.Mode)
        {
            case AuthMode.None:
                builder.AddScheme<AuthenticationSchemeOptions, AnonymousAuthenticationHandler>(AnonymousScheme, null);
                break;
            case AuthMode.Windows:
                builder.AddNegotiate();
                break;
            case AuthMode.Local:
                AddCookie(builder, options, "/login.html");
                break;
            case AuthMode.OpenIdConnect:
                AddCookie(builder, options, "/account/login");
                builder.AddOpenIdConnect(o =>
                {
                    OidcOptions oidc = options.OpenIdConnect;
                    o.Authority = oidc.Authority;
                    o.ClientId = oidc.ClientId;
                    o.ClientSecret = string.IsNullOrEmpty(oidc.ClientSecret) ? null : oidc.ClientSecret;
                    o.ResponseType = "code";
                    o.UsePkce = true;
                    o.SaveTokens = false;
                    o.CallbackPath = oidc.CallbackPath;
                    o.RequireHttpsMetadata = oidc.RequireHttpsMetadata;
                    o.GetClaimsFromUserInfoEndpoint = true;
                    o.MapInboundClaims = false;
                    o.Scope.Clear();
                    foreach (string scope in oidc.Scopes) o.Scope.Add(scope);
                    o.TokenValidationParameters.NameClaimType = oidc.NameClaim;
                    o.TokenValidationParameters.RoleClaimType = oidc.RoleClaim;
                    o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                });
                break;
        }

        services.AddAuthorization(o =>
        {
            // Every endpoint needs a signed-in user unless it says otherwise (the sign-in page and its script)
            o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder(SelectorScheme)
                .RequireAuthenticatedUser().Build();
        });
        services.AddSingleton<IClaimsTransformation, GearheadClaimsTransformation>();
    }

    private static void AddCookie(AuthenticationBuilder builder, AuthOptions options, string? loginPath)
    {
        builder.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, o =>
        {
            o.Cookie.Name = "gearhead.auth";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            o.ExpireTimeSpan = TimeSpan.FromHours(Math.Max(1, options.CookieExpirationHours));
            o.SlidingExpiration = true;
            if (loginPath != null) o.LoginPath = loginPath;
            o.Events.OnRedirectToLogin = context =>
            {
                // The API answers 401 instead of a redirect, so the browser front can show its own sign-in page
                if (IsApiRequest(context.Request))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }
                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
            o.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
    }

    public static bool IsApiRequest(HttpRequest request)
    {
        return request.Path.StartsWithSegments("/api") || request.Path.StartsWithSegments("/mcp");
    }

    public static bool HasApiKey(HttpRequest request)
    {
        if (request.Headers.ContainsKey("X-Api-Key")) return true;
        string? authorization = request.Headers.Authorization;
        return authorization != null && authorization.StartsWith("Bearer ghk_", StringComparison.Ordinal);
    }

    /// <summary>
    /// Requests that change something and are authenticated by the browser (cookie, Windows or no sign-in) must
    /// carry a custom header, which a page of another site cannot add without a CORS preflight this server never
    /// grants. API key requests do not need it: a browser never adds a key by itself.
    /// </summary>
    public static IApplicationBuilder UseGearheadCsrfProtection(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            HttpRequest request = context.Request;
            bool unsafeMethod = !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) ||
                                  HttpMethods.IsOptions(request.Method));
            if (unsafeMethod && request.Path.StartsWithSegments("/api") && !HasApiKey(request) &&
                !request.Headers.ContainsKey(CsrfHeader))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new { error = "The request lacks the " + CsrfHeader + " header." });
                return;
            }
            await next();
        });
    }
}

/// <summary>Mode None: every request is the configured user.</summary>
public sealed class AnonymousAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IOptionsMonitor<AuthOptions> _authOptions;

    public AnonymousAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
                                          UrlEncoder encoder, IOptionsMonitor<AuthOptions> authOptions)
        : base(options, logger, encoder)
    {
        _authOptions = authOptions;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string user = string.IsNullOrWhiteSpace(_authOptions.CurrentValue.AnonymousUser) ? "local"
                                                                                         : _authOptions.CurrentValue.AnonymousUser;
        ClaimsIdentity identity = new(new[] { new Claim(ClaimTypes.Name, user) }, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

/// <summary>"Authorization: Bearer ghk_..." or "X-Api-Key: ghk_...".</summary>
public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IOptionsMonitor<AuthOptions> _authOptions;

    public ApiKeyAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
                                       UrlEncoder encoder, IOptionsMonitor<AuthOptions> authOptions)
        : base(options, logger, encoder)
    {
        _authOptions = authOptions;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? key = Request.Headers["X-Api-Key"];
        if (string.IsNullOrEmpty(key))
        {
            string? authorization = Request.Headers.Authorization;
            if (authorization != null && authorization.StartsWith("Bearer ", StringComparison.Ordinal))
                key = authorization.Substring("Bearer ".Length).Trim();
        }
        if (string.IsNullOrEmpty(key)) return Task.FromResult(AuthenticateResult.NoResult());

        foreach (ApiKeyEntry entry in _authOptions.CurrentValue.ApiKeys)
        {
            if (string.IsNullOrWhiteSpace(entry.UserName) || !SecretHasher.VerifyApiKey(key, entry.KeyHash)) continue;
            List<Claim> claims = new()
            {
                new Claim(ClaimTypes.Name, entry.UserName),
                new Claim("gearhead:api_key", entry.Name)
            };
            claims.AddRange(entry.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
            ClaimsIdentity identity = new(claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
        Logger.LogWarning("A request offered an API key that matches no configured key.");
        return Task.FromResult(AuthenticateResult.Fail("The API key is not valid."));
    }
}

/// <summary>Adds the administrator role to the users the configuration names as administrators.</summary>
public sealed class GearheadClaimsTransformation : IClaimsTransformation
{
    private readonly IOptionsMonitor<AuthOptions> _authOptions;

    public GearheadClaimsTransformation(IOptionsMonitor<AuthOptions> authOptions)
    {
        _authOptions = authOptions;
    }

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated ||
            principal.IsInRole(AuthenticationSetup.AdminRole))
            return Task.FromResult(principal);

        List<string> administrators = _authOptions.CurrentValue.Administrators;
        string? name = UserIdentity.GetUserName(principal);
        bool isAdministrator = (name != null && administrators.Contains(name, StringComparer.OrdinalIgnoreCase)) ||
                               administrators.Any(principal.IsInRole);
        if (isAdministrator)
        {
            ClaimsIdentity extra = new();
            extra.AddClaim(new Claim(identity.RoleClaimType, AuthenticationSetup.AdminRole));
            principal.AddIdentity(extra);
        }
        return Task.FromResult(principal);
    }
}
