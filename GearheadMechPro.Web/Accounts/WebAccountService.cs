// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using GearheadMechPro.Accounts;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Storage;
using Microsoft.Extensions.Options;

namespace GearheadMechPro.Web.Accounts;

/// <summary>
/// The accounts people create themselves: an email and a password, on Supabase or in App_Data\accounts.json. The rules
/// are those of the desktop application, whose source (GearheadMechPro/Accounts) is compiled into this project; this
/// class adds what a server needs - registration only when the administrator allows it, the email domains that may
/// sign in, and names that nobody can register.
/// </summary>
public sealed class WebAccountService
{
    public const string AccountFileName = "accounts.json";
    public const string InvalidCredentials = "The email or password is incorrect.";
    private readonly IOptionsMonitor<AuthOptions> _options;

    public WebAccountService(IOptionsMonitor<AuthOptions> options, WorkspaceStore store)
    {
        _options = options;
        LocalAccountStore.FileName = Path.Combine(store.DataRoot, AccountFileName);
        AccountService.Remote = new ServerAccountProvider(new SupabaseAuthClient(GetSupabaseConfig(options.CurrentValue.Supabase)));
    }

    /// <summary>Accounts live on Supabase; without it they live on this server only.</summary>
    public bool IsOnline => AccountService.IsRemoteConfigured;

    public bool IsRegistrationEnabled => _options.CurrentValue is { Mode: AuthMode.Local, AllowRegistration: true };

    /// <summary>
    /// The settings of the web host first, then what the desktop application reads: supabase.json beside the executable
    /// and the GEARHEAD_SUPABASE_URL and GEARHEAD_SUPABASE_ANON_KEY environment variables.
    /// </summary>
    public static SupabaseConfig GetSupabaseConfig(SupabaseOptions options)
    {
        SupabaseConfig config = SupabaseConfig.Load();
        if (!string.IsNullOrWhiteSpace(options.Url)) config.Url = options.Url.Trim();
        if (!string.IsNullOrWhiteSpace(options.AnonKey)) config.AnonKey = options.AnonKey.Trim();
        if (options.TimeoutSeconds > 0) config.TimeoutSeconds = options.TimeoutSeconds;
        return config;
    }

    public async Task<AccountResult> SignInAsync(string? email, string? password, CancellationToken cancellationToken)
    {
        // A user name that is no email is no account: the same answer as for a wrong password
        if (LocalAccountStore.ValidateEmail(email) != null) return AccountResult.Fail(InvalidCredentials, AccountField.Password);
        if (!IsDomainAllowed(email!)) return AccountResult.Fail("This email address may not sign in on this server.", AccountField.Email);
        return await AccountService.SignInAsync(email, password, keepSignedIn: false, cancellationToken);
    }

    public async Task<AccountResult> SignUpAsync(string? fullName, string? email, string? password,
                                                 CancellationToken cancellationToken)
    {
        if (!IsRegistrationEnabled)
            return AccountResult.Fail("Creating accounts is switched off on this server. Ask the administrator for one.");
        // The form is checked first, so that the messages come in the order of the fields
        string? error;
        if ((error = LocalAccountStore.ValidateFullName(fullName)) != null) return AccountResult.Fail(error, AccountField.FullName);
        if ((error = LocalAccountStore.ValidateEmail(email)) != null) return AccountResult.Fail(error, AccountField.Email);
        if (!IsDomainAllowed(email!))
            return AccountResult.Fail("Accounts on this server need an email address of the organization.", AccountField.Email);
        if (IsReserved(email!))
            return AccountResult.Fail("This email address is reserved. Ask the administrator.", AccountField.Email);
        return await AccountService.SignUpAsync(fullName, email, password, keepSignedIn: false, cancellationToken);
    }

    public bool IsDomainAllowed(string email)
    {
        List<string> domains = _options.CurrentValue.AllowedEmailDomains;
        if (domains.Count == 0) return true;
        string domain = LocalAccountStore.NormalizeEmail(email).Split('@').Last();
        return domains.Any(d => string.Equals(d.Trim().TrimStart('@'), domain, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The user name decides the workspace and the administrator role, so nobody may register a name the configuration
    /// already gives a meaning to: a configured user, an administrator, the user of an API key, the anonymous user.
    /// </summary>
    public bool IsReserved(string email)
    {
        AuthOptions options = _options.CurrentValue;
        string name = LocalAccountStore.NormalizeEmail(email);
        return options.Users.Select(u => u.UserName)
                      .Concat(options.Administrators)
                      .Concat(options.ApiKeys.Select(k => k.UserName))
                      .Append(options.AnonymousUser)
                      .Any(n => string.Equals(n?.Trim(), name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The line under the email in the account menu, as the desktop shows it.</summary>
    public static string GetStatusText(AccountInfo account)
    {
        if (!account.IsCloudAccount) return "Account on this server";
        return account.IsOffline ? "Online account - signed in offline" : "Online account";
    }
}
