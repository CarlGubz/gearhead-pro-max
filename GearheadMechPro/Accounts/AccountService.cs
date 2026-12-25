// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Threading;
using System.Threading.Tasks;

namespace GearheadMechPro.Accounts
{
    // Signs accounts in and up: on Supabase first, and on this computer when Supabase cannot be reached.
    //
    // Supabase answers                      Sign in                                   Sign up
    // ------------------------------------  ----------------------------------------  ----------------------------------------
    // Success                               signed in; the account and the password   created and signed in; kept on this
    //                                       are kept on this computer for offline use computer as well
    // Confirmation required                 refused: confirm the email first          created; confirm the email, then sign in
    // Rejected (wrong password, email       refused - except an account created       refused
    // taken, too many attempts)             offline that Supabase does not know yet,
    //                                       which signs in locally and is created on
    //                                       Supabase (see below)
    // Unreachable (not configured, no       signed in from this computer (offline)    created on this computer only (local)
    // network, timeout, server error)
    //
    // A rejection never falls back to the local copy: when Supabase is reachable it decides, so a password changed or an
    // account removed on Supabase cannot be got round with the password this computer still knows.
    public static class AccountService
    {
        private static IRemoteAuthProvider _remote;
        private static readonly object _lock = new object();


        // Properties
        // The account server; Supabase from SupabaseConfig unless set (tests, another back end)
        public static IRemoteAuthProvider Remote
        {
            get
            {
                lock (_lock)
                {
                    if (_remote == null) _remote = new SupabaseAuthClient(SupabaseConfig.Load());
                    return _remote;
                }
            }
            set { lock (_lock) _remote = value; }
        }
        public static bool IsRemoteConfigured
        {
            get
            {
                try { return Remote.IsConfigured; }
                catch (Exception) { return false; }
            }
        }


        // Methods
        public static async Task<AccountResult> SignInAsync(string email, string password, bool keepSignedIn,
                                                            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email)) return AccountResult.Fail("Enter your email address.", AccountField.Email);
            if (string.IsNullOrEmpty(password)) return AccountResult.Fail("Enter your password.", AccountField.Password);
            email = email.Trim();
            //
            RemoteAuthResult remote = await CallRemoteAsync(r => r.SignInAsync(email, password, cancellationToken)).ConfigureAwait(false);
            switch (remote.Outcome)
            {
                case RemoteAuthOutcome.Success:
                    return await Task.Run(() => KeepRemoteAccount(remote, email, password, keepSignedIn)).ConfigureAwait(false);
                case RemoteAuthOutcome.ConfirmationRequired:
                    return AccountResult.Fail(remote.Error ?? "Confirm your email address first.", AccountField.Email);
                case RemoteAuthOutcome.Rejected:
                    // An account created offline is not on Supabase yet: it signs in locally, and is created there
                    if (IsInvalidCredentials(remote) && LocalAccountStore.IsLocalOnly(email))
                    {
                        AccountResult local = await Task.Run(() => LocalAccountStore.SignIn(email, password, keepSignedIn)).ConfigureAwait(false);
                        if (local.Success) await TryCreateOnRemoteAsync(local.Account, password, cancellationToken).ConfigureAwait(false);
                        return local;
                    }
                    return AccountResult.Fail(remote.Error, AccountField.Password);
                default:
                    // Unreachable: the copy on this computer
                    AccountResult offline = await Task.Run(() => LocalAccountStore.SignIn(email, password, keepSignedIn)).ConfigureAwait(false);
                    if (offline.Success) offline.Account.IsOffline = true;
                    return offline;
            }
        }
        public static async Task<AccountResult> SignUpAsync(string fullName, string email, string password, bool keepSignedIn,
                                                            CancellationToken cancellationToken = default)
        {
            string error;
            if ((error = LocalAccountStore.ValidateFullName(fullName)) != null) return AccountResult.Fail(error, AccountField.FullName);
            if ((error = LocalAccountStore.ValidateEmail(email)) != null) return AccountResult.Fail(error, AccountField.Email);
            if ((error = LocalAccountStore.ValidatePassword(password)) != null) return AccountResult.Fail(error, AccountField.Password);
            fullName = fullName.Trim();
            email = email.Trim();
            //
            RemoteAuthResult remote = await CallRemoteAsync(r => r.SignUpAsync(fullName, email, password, cancellationToken)).ConfigureAwait(false);
            switch (remote.Outcome)
            {
                case RemoteAuthOutcome.Success:
                    if (remote.FullName == null) remote.FullName = fullName;
                    return await Task.Run(() => KeepRemoteAccount(remote, email, password, keepSignedIn)).ConfigureAwait(false);
                case RemoteAuthOutcome.ConfirmationRequired:
                    return AccountResult.Information("Account created. Open the link sent to " + email +
                                                     " to confirm it, then sign in.");
                case RemoteAuthOutcome.Rejected:
                    bool emailTaken = remote.ErrorCode == "user_already_exists" || remote.ErrorCode == "email_exists";
                    bool weak = remote.ErrorCode == "weak_password";
                    return AccountResult.Fail(remote.Error, emailTaken ? AccountField.Email : weak ? AccountField.Password : AccountField.None);
                default:
                    // Unreachable: an account on this computer only, created on Supabase at its first online sign in
                    AccountResult local = await Task.Run(() => LocalAccountStore.SignUp(fullName, email, password, keepSignedIn)).ConfigureAwait(false);
                    if (local.Success) local.Account.IsOffline = true;
                    return local;
            }
        }
        // Ends the session on Supabase, if there is one, and stops keeping the account signed in on this computer
        public static async Task SignOutAsync(AccountInfo account)
        {
            try { LocalAccountStore.SignOut(); } catch (Exception) { }
            if (account == null || account.AccessToken == null) return;
            try
            {
                using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                    await Remote.SignOutAsync(account.AccessToken, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception) { }
        }
        //
        private static async Task<RemoteAuthResult> CallRemoteAsync(Func<IRemoteAuthProvider, Task<RemoteAuthResult>> call)
        {
            try
            {
                IRemoteAuthProvider remote = Remote;
                if (remote == null || !remote.IsConfigured) return RemoteAuthResult.Unreachable("No account server is configured.");
                RemoteAuthResult result = await call(remote).ConfigureAwait(false);
                return result ?? RemoteAuthResult.Unreachable("The account server gave no answer.");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Whatever goes wrong on the way to the server, the accounts on this computer still work
                return RemoteAuthResult.Unreachable(ex.Message);
            }
        }
        private static AccountResult KeepRemoteAccount(RemoteAuthResult remote, string email, string password, bool keepSignedIn)
        {
            string fullName = remote.FullName ?? LocalAccountStore.GetFullName(email);
            AccountInfo account;
            try
            {
                account = LocalAccountStore.SaveRemoteAccount(remote.UserId, fullName, remote.Email ?? email, password, keepSignedIn);
            }
            catch (Exception)
            {
                // Signed in on Supabase; only the offline copy could not be written
                account = new AccountInfo(remote.UserId, fullName ?? email, LocalAccountStore.NormalizeEmail(remote.Email ?? email))
                {
                    RemoteId = remote.UserId,
                };
            }
            account.AccessToken = remote.AccessToken;
            account.RefreshToken = remote.RefreshToken;
            return AccountResult.Ok(account);
        }
        private static async Task TryCreateOnRemoteAsync(AccountInfo account, string password, CancellationToken cancellationToken)
        {
            RemoteAuthResult created = await CallRemoteAsync(r => r.SignUpAsync(account.FullName, account.Email, password,
                                                                                 cancellationToken)).ConfigureAwait(false);
            // Linked only with a session: an account still waiting for its email confirmation keeps signing in locally
            if (created.Outcome != RemoteAuthOutcome.Success || created.UserId == null) return;
            try { LocalAccountStore.LinkRemote(account.Email, created.UserId); } catch (Exception) { }
            account.RemoteId = created.UserId;
            account.AccessToken = created.AccessToken;
            account.RefreshToken = created.RefreshToken;
        }
        private static bool IsInvalidCredentials(RemoteAuthResult remote)
        {
            return remote.ErrorCode == "invalid_credentials" || remote.ErrorCode == "invalid_grant";
        }
    }
}
