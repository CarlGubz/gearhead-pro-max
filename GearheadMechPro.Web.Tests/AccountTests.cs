// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)

using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using GearheadMechPro.Accounts;
using GearheadMechPro.Web.Accounts;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Storage;
using Microsoft.Extensions.Options;
using Xunit;

namespace GearheadMechPro.Web.Tests;

/// <summary>
/// The account classes are those of the desktop application and keep their file and server in static members, so the
/// tests that set them run one after the other.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class AccountCollection
{
    public const string Name = "Accounts";
}

/// <summary>An account server in memory: answers what a test tells it to and keeps what it was asked.</summary>
public sealed class FakeAccountServer : IRemoteAuthProvider
{
    public string Name => "Fake";
    public bool IsConfigured { get; set; } = true;
    public List<string> Calls { get; } = new();
    public Func<string, string, RemoteAuthResult?> OnSignIn { get; set; } = (_, _) => RemoteAuthResult.Unreachable("down");
    public Func<string, string, RemoteAuthResult?> OnSignUp { get; set; } = (_, _) => RemoteAuthResult.Unreachable("down");

    public Task<RemoteAuthResult> SignInAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        Calls.Add("in " + email);
        return Task.FromResult(OnSignIn(email, password)!);
    }

    public Task<RemoteAuthResult> SignUpAsync(string fullName, string email, string password, CancellationToken cancellationToken = default)
    {
        Calls.Add("up " + email);
        return Task.FromResult(OnSignUp(email, password)!);
    }

    public Task SignOutAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        Calls.Add("out " + accessToken);
        return Task.CompletedTask;
    }

    public static RemoteAuthResult Accepted(string email, string id = "remote-1") => new()
    {
        Outcome = RemoteAuthOutcome.Success, UserId = id, Email = email, FullName = "Jane Doe", AccessToken = "access", RefreshToken = "refresh"
    };

    public static RemoteAuthResult Refused(string code, string error = "no") => new()
    {
        Outcome = RemoteAuthOutcome.Rejected, ErrorCode = code, Error = error
    };
}

/// <summary>Every test starts without accounts, in a folder of its own.</summary>
[Collection(AccountCollection.Name)]
public abstract class AccountTestBase : IDisposable
{
    protected const string Password = "Bracket2026";
    protected string Folder { get; } = Path.Combine(Path.GetTempPath(), "gearhead-account-tests-" + Guid.NewGuid().ToString("N"));
    protected string AccountFile => Path.Combine(Folder, "accounts.json");
    protected FakeAccountServer Server { get; } = new();
    // The number of failed attempts is kept per email for as long as the process runs, so every test has its own email
    protected string Email { get; } = "jane." + Guid.NewGuid().ToString("N")[..8] + "@example.com";

    protected AccountTestBase()
    {
        Directory.CreateDirectory(Folder);
        LocalAccountStore.FileName = AccountFile;
        AccountService.Remote = Server;
    }

    public void Dispose()
    {
        LocalAccountStore.FileName = null;
        AccountService.Remote = null;
        try { Directory.Delete(Folder, true); } catch (IOException) { }
        GC.SuppressFinalize(this);
    }
}

public class AccountRuleTests
{
    [Theory]
    [InlineData("jane@example.com", true)]
    [InlineData("  jane@example.com  ", true)]
    [InlineData("jane.doe+cad@mail.example.co", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("jane", false)]
    [InlineData("jane@example", false)]
    [InlineData("jane doe@example.com", false)]
    [InlineData("jane@@example.com", false)]
    public void An_email_needs_a_name_an_at_sign_and_a_domain(string? email, bool valid)
    {
        Assert.Equal(valid, LocalAccountStore.ValidateEmail(email) == null);
    }

    [Theory]
    [InlineData("Bracket2026", null)]
    [InlineData("abcdefg1", null)]
    [InlineData("abcdef1", "Use at least 8 characters.")]
    [InlineData("", "Use at least 8 characters.")]
    [InlineData("abcdefgh", "Use both letters and numbers.")]
    [InlineData("12345678", "Use both letters and numbers.")]
    public void A_password_needs_eight_characters_with_letters_and_numbers(string password, string? error)
    {
        Assert.Equal(error, LocalAccountStore.ValidatePassword(password));
    }

    // The same table is in js/accountrules.test.mjs for the meter of the web page
    [Theory]
    [InlineData("", 0)]
    [InlineData("abc", 1)]
    [InlineData("abcdefgh", 1)]
    [InlineData("abcdefg1", 1)]
    [InlineData("Abcdefg1", 2)]
    [InlineData("Abcdefg1!", 3)]
    [InlineData("Abcdefghijk1!", 4)]
    public void The_strength_meter_rises_with_length_and_variety(string password, int strength)
    {
        Assert.Equal(strength, LocalAccountStore.GetPasswordStrength(password));
    }

    [Theory]
    [InlineData("Jane Doe", "JD")]
    [InlineData("Jane van der Doe", "JD")]
    [InlineData("jane", "J")]
    [InlineData("", "M")]
    public void The_initials_come_from_the_name_or_else_the_email(string name, string initials)
    {
        Assert.Equal(initials, new AccountInfo("1", name, "me@example.com").Initials);
    }
}

public class LocalAccountStoreTests : AccountTestBase
{
    [Fact]
    public void A_new_account_signs_in_with_its_password_only()
    {
        Assert.True(LocalAccountStore.SignUp("Jane Doe", Email, Password, false).Success);
        Assert.True(LocalAccountStore.SignIn(Email.ToUpperInvariant(), Password, false).Success);
        AccountResult wrong = LocalAccountStore.SignIn(Email, Password + "x", false);
        Assert.False(wrong.Success);
        Assert.Equal(AccountField.Password, wrong.Field);
    }

    [Fact]
    public void The_file_holds_a_salted_hash_and_never_the_password()
    {
        LocalAccountStore.SignUp("Jane Doe", Email, Password, false);
        string text = File.ReadAllText(AccountFile);
        Assert.DoesNotContain(Password, text);
        JsonNode account = JsonNode.Parse(text)!["accounts"]![0]!;
        Assert.Equal(32, Convert.FromBase64String(account["passwordHash"]!.GetValue<string>()).Length);
        Assert.Equal(16, Convert.FromBase64String(account["salt"]!.GetValue<string>()).Length);
        Assert.True(account["iterations"]!.GetValue<int>() >= 600_000);
    }

    [Fact]
    public void An_email_has_one_account()
    {
        LocalAccountStore.SignUp("Jane Doe", Email, Password, false);
        AccountResult second = LocalAccountStore.SignUp("Other", " " + Email.ToUpperInvariant() + " ", Password, false);
        Assert.False(second.Success);
        Assert.Equal(AccountField.Email, second.Field);
    }

    [Fact]
    public void Five_wrong_passwords_lock_the_account_for_a_while()
    {
        LocalAccountStore.SignUp("Jane Doe", Email, Password, false);
        for (int i = 0; i < 5; i++) Assert.Contains("incorrect", LocalAccountStore.SignIn(Email, "wrong-pass-1", false).Error);
        AccountResult locked = LocalAccountStore.SignIn(Email, Password, false);
        Assert.False(locked.Success);
        Assert.StartsWith("Too many attempts", locked.Error);
    }

    [Fact]
    public void An_unknown_email_gets_the_answer_of_a_wrong_password()
    {
        AccountResult unknown = LocalAccountStore.SignIn(Email, Password, false);
        Assert.Equal(WebAccountService.InvalidCredentials, unknown.Error);
        Assert.Equal(AccountField.Password, unknown.Field);
    }

    [Fact]
    public void A_damaged_file_is_set_aside_and_not_lost()
    {
        File.WriteAllText(AccountFile, "{ not json");
        Assert.False(LocalAccountStore.HasAccounts);
        Assert.Single(Directory.GetFiles(Folder, "accounts.json.damaged-*"));
        Assert.True(LocalAccountStore.SignUp("Jane Doe", Email, Password, false).Success);
    }
}

public class AccountServiceTests : AccountTestBase
{
    [Fact]
    public async Task An_account_of_the_server_signs_in_offline_later()
    {
        Server.OnSignIn = (email, _) => FakeAccountServer.Accepted(email);
        AccountResult online = await AccountService.SignInAsync(Email, Password, false, TestContext.Current.CancellationToken);
        Assert.True(online.Success);
        Assert.False(online.Account.IsOffline);
        Assert.Equal("Online account", WebAccountService.GetStatusText(online.Account));
        //
        Server.OnSignIn = (_, _) => RemoteAuthResult.Unreachable("down");
        AccountResult offline = await AccountService.SignInAsync(Email, Password, false, TestContext.Current.CancellationToken);
        Assert.True(offline.Success);
        Assert.Equal("Online account - signed in offline", WebAccountService.GetStatusText(offline.Account));
    }

    [Fact]
    public async Task A_password_the_server_refuses_is_not_tried_on_the_local_copy()
    {
        Server.OnSignIn = (email, _) => FakeAccountServer.Accepted(email);
        await AccountService.SignInAsync(Email, Password, false, TestContext.Current.CancellationToken);
        Server.OnSignIn = (_, _) => FakeAccountServer.Refused("invalid_credentials", "The email or password is incorrect.");
        Assert.False((await AccountService.SignInAsync(Email, Password, false, TestContext.Current.CancellationToken)).Success);
    }

    [Fact]
    public async Task An_email_to_confirm_is_news_and_no_account_yet()
    {
        Server.OnSignUp = (_, _) => new RemoteAuthResult { Outcome = RemoteAuthOutcome.ConfirmationRequired };
        AccountResult result = await AccountService.SignUpAsync("Jane Doe", Email, Password, false, TestContext.Current.CancellationToken);
        Assert.False(result.Success);
        Assert.True(result.IsInformation);
        Assert.Contains(Email, result.Error);
        Assert.False(LocalAccountStore.HasAccounts);
    }

    [Theory]
    [InlineData("email_exists", AccountField.Email)]
    [InlineData("weak_password", AccountField.Password)]
    [InlineData("signup_disabled", AccountField.None)]
    public async Task A_refused_registration_names_its_field(string code, AccountField field)
    {
        Server.OnSignUp = (_, _) => FakeAccountServer.Refused(code);
        AccountResult result = await AccountService.SignUpAsync("Jane Doe", Email, Password, false, TestContext.Current.CancellationToken);
        Assert.False(result.Success);
        Assert.Equal(field, result.Field);
    }
}

public class SupabaseAuthClientTests
{
    [Fact]
    public async Task The_sign_in_request_is_the_one_supabase_documents()
    {
        Handler handler = new(HttpStatusCode.OK, """
            {"access_token":"a","refresh_token":"r","user":{"id":"u1","email":"jane@example.com","user_metadata":{"full_name":"Jane Doe"}}}
            """);
        RemoteAuthResult result = await Client(handler).SignInAsync("jane@example.com", "pw", TestContext.Current.CancellationToken);
        Assert.Equal(RemoteAuthOutcome.Success, result.Outcome);
        Assert.Equal(("u1", "Jane Doe", "a"), (result.UserId, result.FullName, result.AccessToken));
        Assert.Equal("https://project.supabase.co/auth/v1/token?grant_type=password", handler.Url);
        Assert.Equal("anon", handler.ApiKey);
        Assert.Equal("jane@example.com", JsonNode.Parse(handler.Body!)!["email"]!.GetValue<string>());
    }

    [Theory]
    [InlineData(200, """{"id":"u1","email":"a@b.co"}""", RemoteAuthOutcome.ConfirmationRequired)]
    [InlineData(400, """{"error_code":"invalid_credentials"}""", RemoteAuthOutcome.Rejected)]
    [InlineData(400, """{"error_code":"email_not_confirmed"}""", RemoteAuthOutcome.ConfirmationRequired)]
    [InlineData(429, """{"msg":"slow down"}""", RemoteAuthOutcome.Rejected)]
    [InlineData(404, "", RemoteAuthOutcome.Unreachable)]
    [InlineData(503, "down", RemoteAuthOutcome.Unreachable)]
    [InlineData(200, "<html>a captive portal</html>", RemoteAuthOutcome.Unreachable)]
    [InlineData(200, """{"access_token":"a"}""", RemoteAuthOutcome.Unreachable)]
    public void Every_answer_has_one_meaning(int status, string body, RemoteAuthOutcome outcome)
    {
        Assert.Equal(outcome, SupabaseAuthClient.Interpret((HttpStatusCode)status, body).Outcome);
    }

    [Fact]
    public async Task No_network_and_no_configuration_count_as_unreachable()
    {
        SupabaseAuthClient offline = Client(new Handler(new HttpRequestException("no network")));
        Assert.Equal(RemoteAuthOutcome.Unreachable, (await offline.SignInAsync("a@b.co", "pw", TestContext.Current.CancellationToken)).Outcome);
        Handler unused = new(HttpStatusCode.OK, "{}");
        SupabaseAuthClient placeholder = new(new SupabaseConfig(), unused);
        Assert.False(placeholder.IsConfigured);
        Assert.Equal(RemoteAuthOutcome.Unreachable, (await placeholder.SignInAsync("a@b.co", "pw", TestContext.Current.CancellationToken)).Outcome);
        Assert.Null(unused.Url);
    }

    [Theory]
    [InlineData("https://project.supabase.co", "anon", true)]
    [InlineData("http://project.supabase.co", "anon", false)]      // passwords are sent over TLS only
    [InlineData("project.supabase.co", "anon", false)]
    [InlineData("https://project.supabase.co", "", false)]
    public void A_configuration_needs_an_https_address_and_a_key(string url, string key, bool configured)
    {
        Assert.Equal(configured, new SupabaseConfig { Url = url, AnonKey = key }.IsConfigured);
    }

    private static SupabaseAuthClient Client(HttpMessageHandler handler)
    {
        return new SupabaseAuthClient(new SupabaseConfig { Url = "https://project.supabase.co/", AnonKey = "anon" }, handler);
    }

    private sealed class Handler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _answer = "";
        private readonly Exception? _exception;
        public string? Url { get; private set; }
        public string? ApiKey { get; private set; }
        public string? Body { get; private set; }

        public Handler(HttpStatusCode status, string answer) { _status = status; _answer = answer; }
        public Handler(Exception exception) { _exception = exception; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_exception != null) throw _exception;
            Url = request.RequestUri!.ToString();
            ApiKey = request.Headers.GetValues("apikey").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status) { Content = new StringContent(_answer, new MediaTypeHeaderValue("application/json")) };
        }
    }
}

/// <summary>What the web host adds to the accounts of the desktop application.</summary>
public class WebAccountServiceTests : AccountTestBase
{
    private readonly AuthOptions _options = new() { AllowRegistration = true };

    private WebAccountService Create()
    {
        Options.GearheadWebOptions web = new();
        web.Storage.DataRoot = Folder;
        WorkspaceStore store = new(new StaticOptions<Options.GearheadWebOptions>(web), new TestEnvironment(Folder));
        WebAccountService service = new(new StaticOptions<AuthOptions>(_options), store);
        AccountService.Remote = new ServerAccountProvider(Server);
        return service;
    }

    [Fact]
    public async Task Registration_is_off_unless_the_administrator_allows_it()
    {
        Assert.False(new AuthOptions().AllowRegistration);
        _options.AllowRegistration = false;
        Server.IsConfigured = false;
        AccountResult result = await Create().SignUpAsync("Jane Doe", Email, Password, TestContext.Current.CancellationToken);
        Assert.False(result.Success);
        Assert.Contains("switched off", result.Error);
        Assert.False(File.Exists(AccountFile));
    }

    [Fact]
    public async Task Without_an_account_server_accounts_live_in_the_data_root()
    {
        Server.IsConfigured = false;
        WebAccountService service = Create();
        AccountResult created = await service.SignUpAsync("Jane Doe", Email, Password, TestContext.Current.CancellationToken);
        Assert.True(created.Success, created.Error);
        Assert.Equal("Account on this server", WebAccountService.GetStatusText(created.Account));
        Assert.True(File.Exists(AccountFile));
        Assert.True((await service.SignInAsync(Email, Password, TestContext.Current.CancellationToken)).Success);
        Assert.Null(LocalAccountStore.GetRememberedAccount());      // that is for the one person of a desktop
    }

    [Fact]
    public async Task While_the_account_server_is_down_nobody_can_claim_an_email()
    {
        AccountResult result = await Create().SignUpAsync("Mallory", Email, Password, TestContext.Current.CancellationToken);
        Assert.False(result.Success);
        Assert.Contains("cannot be reached", result.Error);
        Assert.False(LocalAccountStore.HasAccounts);
    }

    [Theory]
    [InlineData("jane@contoso.com", true)]
    [InlineData("jane@CONTOSO.com", true)]
    [InlineData("jane@evil-contoso.com", false)]
    [InlineData("jane@contoso.com.evil.net", false)]
    [InlineData("jane@mail.contoso.com", false)]
    public async Task Only_the_email_domains_of_the_organization_get_in(string email, bool allowed)
    {
        _options.AllowedEmailDomains.Add("@contoso.com");
        Server.OnSignIn = (e, _) => FakeAccountServer.Accepted(e);
        WebAccountService service = Create();
        Assert.Equal(allowed, service.IsDomainAllowed(email));
        Assert.Equal(allowed, (await service.SignInAsync(email, Password, TestContext.Current.CancellationToken)).Success);
        Assert.Equal(allowed ? 1 : 0, Server.Calls.Count);
    }

    [Theory]
    [InlineData("user@contoso.com")]
    [InlineData("ADMIN@contoso.com")]
    [InlineData("robot@contoso.com")]
    [InlineData("anyone@contoso.com")]
    public async Task A_name_the_configuration_uses_cannot_be_registered(string email)
    {
        _options.Users.Add(new LocalUser { UserName = "user@contoso.com" });
        _options.Administrators.Add("admin@contoso.com");
        _options.ApiKeys.Add(new ApiKeyEntry { UserName = "robot@contoso.com" });
        _options.AnonymousUser = "anyone@contoso.com";
        AccountResult result = await Create().SignUpAsync("Mallory", email, Password, TestContext.Current.CancellationToken);
        Assert.False(result.Success);
        Assert.Contains("reserved", result.Error);
        Assert.Empty(Server.Calls);
    }

    [Fact]
    public async Task Signing_out_of_the_browser_leaves_the_desktop_signed_in()
    {
        await new ServerAccountProvider(Server).SignOutAsync("access", TestContext.Current.CancellationToken);
        Assert.Empty(Server.Calls);
    }

    [Fact]
    public void The_settings_of_the_host_name_the_supabase_project()
    {
        SupabaseConfig config = WebAccountService.GetSupabaseConfig(new SupabaseOptions
        {
            Url = " https://project.supabase.co ", AnonKey = "anon", TimeoutSeconds = 3
        });
        Assert.True(config.IsConfigured);
        Assert.Equal("https://project.supabase.co/auth/v1", config.AuthBaseUrl);
        Assert.Equal(3, config.TimeoutSeconds);
    }
}
