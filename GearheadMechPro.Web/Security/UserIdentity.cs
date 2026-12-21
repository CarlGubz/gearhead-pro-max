// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Claims;
using System.Text;

namespace GearheadMechPro.Web.Security;

/// <summary>Who a request is, and the folder name of their workspace.</summary>
public static class UserIdentity
{
    public static string? GetUserName(ClaimsPrincipal principal)
    {
        string? name = principal.Identity?.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            name = principal.FindFirst("preferred_username")?.Value ?? principal.FindFirst("email")?.Value ??
                   principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst("sub")?.Value;
        }
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    public static string RequireUserName(ClaimsPrincipal principal)
    {
        return GetUserName(principal) ?? throw new UnauthorizedAccessException("The request has no user name.");
    }

    public static bool IsAdministrator(ClaimsPrincipal principal)
    {
        return principal.IsInRole(AuthenticationSetup.AdminRole);
    }

    /// <summary>
    /// A folder name for a user: letters, digits, '-' and '_' are kept, everything else (a dot, a domain backslash,
    /// an '@') becomes '_', and a short hash of the exact name is appended, so two names that map to the same
    /// letters never share a workspace.
    /// </summary>
    public static string ToFolderName(string userName)
    {
        StringBuilder text = new();
        foreach (char c in userName.Trim().ToLowerInvariant())
        {
            text.Append(char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
        }
        string safe = text.ToString();
        if (safe.Length > 40) safe = safe.Substring(0, 40);
        if (safe.Length == 0) safe = "user";
        string hash = SecretHasher.HashApiKey(userName.Trim().ToLowerInvariant()).Substring(0, 8);
        return safe + "-" + hash;
    }
}
