// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GearheadMechPro.Accounts
{
    // What an account server answered
    public enum RemoteAuthOutcome
    {
        Success,                 // signed in; the result has the user and the session tokens
        ConfirmationRequired,    // the account exists but its email must be confirmed first
        Rejected,                // the server answered no: wrong password, email taken, too many attempts...
        Unreachable,             // no answer: not configured, no network, timeout, server error - fall back to local
    }

    public sealed class RemoteAuthResult
    {
        public RemoteAuthOutcome Outcome { get; set; }
        public string UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public string Error { get; set; }
        public string ErrorCode { get; set; }
        public static RemoteAuthResult Unreachable(string reason)
        {
            return new RemoteAuthResult { Outcome = RemoteAuthOutcome.Unreachable, Error = reason };
        }
    }

    // An account server. AccountService uses Supabase; tests and other back ends give their own
    public interface IRemoteAuthProvider
    {
        string Name { get; }
        bool IsConfigured { get; }
        Task<RemoteAuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken = default);
        Task<RemoteAuthResult> SignUpAsync(string fullName, string email, string password, CancellationToken cancellationToken = default);
        Task SignOutAsync(string accessToken, CancellationToken cancellationToken = default);
    }

    // Supabase Auth (GoTrue) over its REST API:
    //   sign in   POST {url}/auth/v1/token?grant_type=password   { email, password }
    //   sign up   POST {url}/auth/v1/signup                      { email, password, data: { full_name } }
    //   sign out  POST {url}/auth/v1/logout                      Authorization: Bearer <access token>
    // Every request carries the anon key in the apikey header.
    //
    // PLACEHOLDER: this works against a real project once SupabaseConfig has its URL and anon key. Not done yet:
    // refreshing the session (grant_type=refresh_token), keeping the refresh token between starts (encrypted with
    // DPAPI), password reset (/auth/v1/recover) and a profiles table.
    public sealed class SupabaseAuthClient : IRemoteAuthProvider
    {
        private readonly SupabaseConfig _config;
        private readonly HttpClient _http;

        public SupabaseAuthClient(SupabaseConfig config) : this(config, new HttpClientHandler()) { }
        public SupabaseAuthClient(SupabaseConfig config, HttpMessageHandler handler)
        {
            _config = config ?? new SupabaseConfig();
            _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(Math.Max(1, _config.TimeoutSeconds)) };
        }

        public string Name { get { return "Supabase"; } }
        public bool IsConfigured { get { return _config.IsConfigured; } }

        public Task<RemoteAuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
        {
            return SendAsync("/token?grant_type=password", new { email, password }, null, cancellationToken);
        }
        public Task<RemoteAuthResult> SignUpAsync(string fullName, string email, string password,
                                                  CancellationToken cancellationToken = default)
        {
            return SendAsync("/signup", new { email, password, data = new { full_name = fullName } }, null, cancellationToken);
        }
        public async Task SignOutAsync(string accessToken, CancellationToken cancellationToken = default)
        {
            if (!IsConfigured || string.IsNullOrEmpty(accessToken)) return;
            try
            {
                await SendAsync("/logout", new { }, accessToken, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The session ends on the server when it expires
            }
        }

        private async Task<RemoteAuthResult> SendAsync(string path, object body, string bearer, CancellationToken cancellationToken)
        {
            if (!IsConfigured) return RemoteAuthResult.Unreachable("Supabase is not configured.");
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _config.AuthBaseUrl + path))
                {
                    request.Headers.Add("apikey", _config.AnonKey);
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer ?? _config.AnonKey);
                    request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                    using (HttpResponseMessage response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false))
                    {
                        string text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                        return Interpret(response.StatusCode, text);
                    }
                }
            }
            catch (HttpRequestException ex)
            {
                return RemoteAuthResult.Unreachable(ex.Message);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return RemoteAuthResult.Unreachable("Supabase did not answer in time.");
            }
        }
        // Public for tests
        public static RemoteAuthResult Interpret(HttpStatusCode status, string body)
        {
            int code = (int)status;
            JsonElement root = default;
            bool hasJson = false;
            try
            {
                if (!string.IsNullOrWhiteSpace(body))
                {
                    root = JsonDocument.Parse(body).RootElement;
                    hasJson = root.ValueKind == JsonValueKind.Object;
                }
            }
            catch (JsonException) { }
            // A server error, a missing endpoint (wrong URL) or an answer that is not Supabase's: not reachable as such
            if (code >= 500 || code == 404 || code == 408 || (!hasJson && code >= 200 && code < 300))
                return RemoteAuthResult.Unreachable("Supabase answered " + code + ".");
            //
            if (code >= 200 && code < 300)
            {
                // A session: signed in. Only a user: the email has to be confirmed first
                JsonElement user;
                bool hasSession = TryGetString(root, "access_token") != null;
                if (hasSession && root.TryGetProperty("user", out user)) { }
                else user = root;
                RemoteAuthResult result = new RemoteAuthResult
                {
                    Outcome = hasSession ? RemoteAuthOutcome.Success : RemoteAuthOutcome.ConfirmationRequired,
                    AccessToken = TryGetString(root, "access_token"),
                    RefreshToken = TryGetString(root, "refresh_token"),
                    UserId = TryGetString(user, "id"),
                    Email = TryGetString(user, "email"),
                };
                JsonElement metadata;
                if (user.ValueKind == JsonValueKind.Object && user.TryGetProperty("user_metadata", out metadata))
                    result.FullName = TryGetString(metadata, "full_name");
                if (result.Outcome == RemoteAuthOutcome.Success && result.UserId == null)
                    return RemoteAuthResult.Unreachable("Supabase answered without a user.");
                return result;
            }
            // 4xx: the server said no
            string errorCode = hasJson ? (TryGetString(root, "error_code") ?? TryGetString(root, "error")) : null;
            string message = hasJson ? (TryGetString(root, "msg") ?? TryGetString(root, "error_description") ??
                                        TryGetString(root, "message")) : null;
            RemoteAuthResult rejected = new RemoteAuthResult { Outcome = RemoteAuthOutcome.Rejected, ErrorCode = errorCode };
            switch (errorCode)
            {
                case "invalid_credentials":
                case "invalid_grant":
                    rejected.Error = "The email or password is incorrect.";
                    break;
                case "email_not_confirmed":
                    rejected.Outcome = RemoteAuthOutcome.ConfirmationRequired;
                    rejected.Error = "Confirm your email address first: open the link Supabase sent you.";
                    break;
                case "user_already_exists":
                case "email_exists":
                    rejected.Error = "An account with this email already exists. Sign in instead.";
                    break;
                case "weak_password":
                    rejected.Error = message ?? "The password is too weak.";
                    break;
                default:
                    if (code == 429) rejected.Error = "Too many attempts. Try again in a minute.";
                    else rejected.Error = message ?? ("The account server refused the request (" + code + ").");
                    break;
            }
            return rejected;
        }
        private static string TryGetString(JsonElement element, string name)
        {
            JsonElement value;
            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value) &&
                value.ValueKind == JsonValueKind.String)
                return value.GetString();
            return null;
        }
    }
}
