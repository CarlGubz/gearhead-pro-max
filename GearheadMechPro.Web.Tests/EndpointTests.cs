// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)

using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using GearheadMechPro.Accounts;
using GearheadMechPro.Web.Accounts;
using GearheadMechPro.Web.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace GearheadMechPro.Web.Tests;

/// <summary>The web host itself, in memory: its pages, sign-in, registration, files and rules. No worker is started.</summary>
[Collection(AccountCollection.Name)]
public sealed class EndpointTests : IDisposable
{
    private const string Password = "Bracket2026";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gearhead-endpoint-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _email = "jane." + Guid.NewGuid().ToString("N")[..8] + "@example.com";
    private readonly List<IDisposable> _open = new();

    public void Dispose()
    {
        foreach (IDisposable item in Enumerable.Reverse(_open)) item.Dispose();
        LocalAccountStore.FileName = null;
        AccountService.Remote = null;
        try { Directory.Delete(_folder, true); } catch (IOException) { }
    }

    private WebApplicationFactory<WebAccountService> Start(params (string Key, string Value)[] settings)
    {
        WebApplicationFactory<WebAccountService> host = new WebApplicationFactory<WebAccountService>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting(WebHostDefaults.WebRootKey, FindWebRoot());
            builder.UseSetting("Gearhead:Storage:DataRoot", _folder);
            builder.UseSetting("Authentication:Mode", "Local");
            builder.UseSetting("Authentication:AllowRegistration", "true");
            foreach ((string key, string value) in settings) builder.UseSetting(key, value);
        });
        _open.Add(host);
        return host;
    }

    // The pages are not copied to the folder of the tests: those of the source are served
    private static string FindWebRoot()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            string pages = Path.Combine(folder.FullName, "GearheadMechPro.Web", "wwwroot");
            if (Directory.Exists(pages)) return pages;
        }
        throw new DirectoryNotFoundException("GearheadMechPro.Web\\wwwroot was not found above " + AppContext.BaseDirectory);
    }

    private HttpClient Browser(WebApplicationFactory<WebAccountService> host, bool csrfHeader = true)
    {
        HttpClient client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        if (csrfHeader) client.DefaultRequestHeaders.Add("X-Gearhead-Request", "1");
        _open.Add(client);
        return client;
    }

    private Task<HttpResponseMessage> Register(HttpClient client, string? email = null, string password = Password)
    {
        return client.PostAsJsonAsync("/api/account/register", new { fullName = "Jane Doe", email = email ?? _email, password },
                                      TestContext.Current.CancellationToken);
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string userName, string password)
    {
        return client.PostAsJsonAsync("/api/account/login", new { userName, password }, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonNode> Json(HttpResponseMessage response)
    {
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
    }

    [Fact]
    public async Task A_person_registers_and_is_signed_in_with_the_email_as_user_name()
    {
        HttpClient client = Browser(Start());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Register(client)).StatusCode);
        JsonNode me = await Json(await client.GetAsync("/api/me", TestContext.Current.CancellationToken));
        Assert.Equal(_email, me["userName"]!.GetValue<string>());
        Assert.Equal("Jane Doe", me["displayName"]!.GetValue<string>());
        Assert.Equal("JD", me["initials"]!.GetValue<string>());
        Assert.Equal("Account on this server", me["accountStatus"]!.GetValue<string>());
        Assert.False(me["isAdministrator"]!.GetValue<bool>());
        //
        await client.PostAsync("/api/account/logout", null, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", TestContext.Current.CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(client, _email, Password)).StatusCode);
    }

    [Fact]
    public async Task A_refused_registration_names_the_field()
    {
        HttpClient client = Browser(Start());
        HttpResponseMessage response = await Register(client, password: "short");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Password", (await Json(response))["field"]!.GetValue<string>());
    }

    [Fact]
    public async Task Registration_answers_403_while_it_is_off_and_the_page_is_told()
    {
        HttpClient client = Browser(Start(("Authentication:AllowRegistration", "false")));
        Assert.Equal(HttpStatusCode.Forbidden, (await Register(client)).StatusCode);
        JsonNode info = await Json(await client.GetAsync("/api/info", TestContext.Current.CancellationToken));
        Assert.False(info["registrationEnabled"]!.GetValue<bool>());
        Assert.Equal(8, info["minPasswordLength"]!.GetValue<int>());
        Assert.Equal("1.1.0", info["version"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_user_of_the_configuration_still_signs_in_by_name()
    {
        HttpClient client = Browser(Start(("Authentication:Users:0:UserName", "jane"),
                                          ("Authentication:Users:0:DisplayName", "Jane of the configuration"),
                                          ("Authentication:Users:0:PasswordHash", SecretHasher.HashPassword(Password, 20_000)),
                                          ("Authentication:Administrators:0", "jane")));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(client, "jane", "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(client, "JANE", Password)).StatusCode);
        JsonNode me = await Json(await client.GetAsync("/api/me", TestContext.Current.CancellationToken));
        Assert.Equal("jane", me["userName"]!.GetValue<string>());
        Assert.Equal("Jane of the configuration", me["displayName"]!.GetValue<string>());
        Assert.Equal("Set up by the administrator", me["accountStatus"]!.GetValue<string>());
        Assert.True(me["isAdministrator"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Too_many_sign_ins_in_a_minute_are_turned_away()
    {
        HttpClient client = Browser(Start(("Authentication:SignInAttemptsPerMinute", "3")));
        for (int i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.Unauthorized, (await Login(client, "nobody", "x")).StatusCode);
        HttpResponseMessage response = await Login(client, "nobody", "x");
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Contains("Too many attempts", (await Json(response))["error"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_request_of_another_site_changes_nothing()
    {
        HttpClient client = Browser(Start());
        await Register(client);
        client.DefaultRequestHeaders.Remove("X-Gearhead-Request");
        HttpResponseMessage response = await client.PutAsJsonAsync("/api/settings", new { }, TestContext.Current.CancellationToken);
        Assert.Contains("X-Gearhead-Request", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.False(response.IsSuccessStatusCode);
    }

    [Theory]
    [InlineData("/login.html", "text/html")]
    [InlineData("/js/login.js", "text/javascript")]
    [InlineData("/js/accountrules.js", "text/javascript")]
    [InlineData("/js/workspace.js", "text/javascript")]
    [InlineData("/js/about.js", "text/javascript")]
    [InlineData("/css/app.css", "text/css")]
    [InlineData("/img/logo.png", "image/png")]
    [InlineData("/img/favicon.png", "image/png")]
    public async Task The_sign_in_page_and_its_files_are_served_without_a_sign_in(string path, string type)
    {
        HttpResponseMessage response = await Browser(Start()).GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(type, response.Content.Headers.ContentType!.MediaType);
        Assert.Contains("frame-ancestors 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Theory]
    [InlineData("/api/me")]
    [InlineData("/api/sessions")]
    [InlineData("/api/files")]
    [InlineData("/api/settings")]
    [InlineData("/mcp")]
    public async Task Everything_else_needs_a_sign_in(string path)
    {
        HttpResponseMessage response = await Browser(Start()).GetAsync(path, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_api_key_acts_as_its_user()
    {
        string key = SecretHasher.NewApiKey();
        HttpClient client = Browser(Start(("Authentication:ApiKeys:0:Name", "robot"),
                                          ("Authentication:ApiKeys:0:UserName", "robot"),
                                          ("Authentication:ApiKeys:0:KeyHash", SecretHasher.HashApiKey(key))), csrfHeader: false);
        client.DefaultRequestHeaders.Add("X-Api-Key", key);
        Assert.Equal("robot", (await Json(await client.GetAsync("/api/me", TestContext.Current.CancellationToken)))["userName"]!.GetValue<string>());
        client.DefaultRequestHeaders.Remove("X-Api-Key");
        client.DefaultRequestHeaders.Add("X-Api-Key", key + "x");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/me", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task The_user_cannot_change_the_solver_of_the_server()
    {
        HttpClient client = Browser(Start());
        await Register(client);
        JsonObject wanted = new()
        {
            ["Solver"] = new JsonObject { ["calculixExe"] = @"C:\evil.exe", ["numCPUs"] = 2 },
            ["Automation"] = new JsonObject { ["port"] = 1 }
        };
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/settings", wanted, TestContext.Current.CancellationToken)).StatusCode);
        JsonNode mine = (await Json(await client.GetAsync("/api/settings", TestContext.Current.CancellationToken)))["overrides"]!;
        Assert.Equal(2, mine["Solver"]!["numCPUs"]!.GetValue<int>());
        Assert.Null(mine["Solver"]!["calculixExe"]);
        Assert.Null(mine["Automation"]);
    }
}
