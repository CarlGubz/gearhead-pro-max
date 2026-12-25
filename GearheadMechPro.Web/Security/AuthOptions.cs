// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

namespace GearheadMechPro.Web.Security;

public enum AuthMode
{
    /// <summary>No sign-in: every request is the one configured user. For a workstation or a trusted network only.</summary>
    None,
    /// <summary>User names and password hashes kept in the configuration, with a sign-in page.</summary>
    Local,
    /// <summary>Windows (Kerberos/NTLM) sign-in, for an on-premise domain.</summary>
    Windows,
    /// <summary>OpenID Connect: Microsoft Entra ID, Keycloak, Okta, Auth0, ADFS...</summary>
    OpenIdConnect
}

/// <summary>The "Authentication" section of appsettings.json.</summary>
public sealed class AuthOptions
{
    public const string SectionName = "Authentication";

    public AuthMode Mode { get; set; } = AuthMode.Local;

    /// <summary>The user every request is in Mode None.</summary>
    public string AnonymousUser { get; set; } = "local";

    /// <summary>User names (or, with OpenID Connect, the value of the role claim) that may see and stop every session.</summary>
    public List<string> Administrators { get; set; } = new();

    /// <summary>How long a sign-in lasts without activity.</summary>
    public int CookieExpirationHours { get; set; } = 12;

    public List<LocalUser> Users { get; set; } = new();

    /// <summary>Keys for scripts and AI agents (REST API and the /mcp proxy). Only the SHA-256 of a key is stored.</summary>
    public List<ApiKeyEntry> ApiKeys { get; set; } = new();

    public OidcOptions OpenIdConnect { get; set; } = new();

    /// <summary>
    /// Mode Local: shows "Create account" on the sign-in page. Off by default, because every account may run Python on
    /// this server.
    /// </summary>
    public bool AllowRegistration { get; set; }

    /// <summary>The email domains accounts may be created and signed in with, such as "contoso.com". Empty allows all.</summary>
    public List<string> AllowedEmailDomains { get; set; } = new();

    /// <summary>Mode Local: the Supabase project the accounts live in, the one of the desktop application.</summary>
    public SupabaseOptions Supabase { get; set; } = new();

    /// <summary>Sign-ins and registrations accepted per client address and minute. 0 for no limit.</summary>
    public int SignInAttemptsPerMinute { get; set; } = 30;
}

/// <summary>
/// Empty values are taken from what the desktop application reads: supabase.json beside the executable, or the
/// environment variables GEARHEAD_SUPABASE_URL and GEARHEAD_SUPABASE_ANON_KEY.
/// </summary>
public sealed class SupabaseOptions
{
    public string Url { get; set; } = "";
    /// <summary>The anon (publishable) key. Never the service_role key.</summary>
    public string AnonKey { get; set; } = "";
    /// <summary>How long Supabase may take before a sign-in uses the copy on this server. 0 keeps the default of 8.</summary>
    public int TimeoutSeconds { get; set; }
}

public sealed class LocalUser
{
    public string UserName { get; set; } = "";
    /// <summary>PBKDF2 hash written by "GearheadMechPro.Web hash-password".</summary>
    public string PasswordHash { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public List<string> Roles { get; set; } = new();
}

public sealed class ApiKeyEntry
{
    /// <summary>A label shown in the log.</summary>
    public string Name { get; set; } = "";
    /// <summary>The user the key acts as: its sessions and its files.</summary>
    public string UserName { get; set; } = "";
    /// <summary>The SHA-256 of the key, as hex, written by "GearheadMechPro.Web new-api-key".</summary>
    public string KeyHash { get; set; } = "";
    public List<string> Roles { get; set; } = new();
}

public sealed class OidcOptions
{
    public string Authority { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public List<string> Scopes { get; set; } = new() { "openid", "profile", "email" };
    /// <summary>The claim that names the user: its workspace folder is derived from it.</summary>
    public string NameClaim { get; set; } = "preferred_username";
    public string RoleClaim { get; set; } = "roles";
    public string CallbackPath { get; set; } = "/signin-oidc";
    public bool RequireHttpsMetadata { get; set; } = true;
}
