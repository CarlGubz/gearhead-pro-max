// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using GearheadMechPro.Accounts;

namespace GearheadMechPro.Web.Accounts;

/// <summary>
/// The account server as a shared web server may use it. It differs from the desktop in one rule: while the account
/// server cannot be reached, no account is created. On a computer of one person an account created offline is that
/// person's; on a server it would let anyone claim the email, and with it the workspace, of somebody else.
/// </summary>
public sealed class ServerAccountProvider : IRemoteAuthProvider
{
    public const string UnreachableCode = "account_server_unreachable";
    private readonly IRemoteAuthProvider _inner;

    public ServerAccountProvider(IRemoteAuthProvider inner)
    {
        _inner = inner;
    }

    public string Name => _inner.Name;
    public bool IsConfigured => _inner.IsConfigured;

    public Task<RemoteAuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        return _inner.SignInAsync(email, password, cancellationToken);
    }

    public async Task<RemoteAuthResult> SignUpAsync(string fullName, string email, string password,
                                                    CancellationToken cancellationToken = default)
    {
        RemoteAuthResult result;
        try
        {
            result = await _inner.SignUpAsync(fullName, email, password, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            result = RemoteAuthResult.Unreachable(exception.Message);
        }
        if (result.Outcome != RemoteAuthOutcome.Unreachable) return result;
        return new RemoteAuthResult
        {
            Outcome = RemoteAuthOutcome.Rejected,
            ErrorCode = UnreachableCode,
            Error = "The account server cannot be reached, so no account can be created now. Try again in a few minutes."
        };
    }

    /// <summary>
    /// Nothing: the web host keeps a cookie of its own and drops the session of the account server at once. Ending that
    /// session here would sign the person out of the desktop application as well.
    /// </summary>
    public Task SignOutAsync(string accessToken, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
