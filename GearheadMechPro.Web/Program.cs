// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// The web edition of Gearhead Mech Pro. The browser front (wwwroot) talks to this host over /api; this host runs
// every session's model in a Gearhead Mech Pro worker process of its own and reaches it through the worker's
// automation server. Runs under Kestrel, IIS (ASP.NET Core Module), as a Windows service or in a Windows container.

using System.Net;
using System.Threading.RateLimiting;
using GearheadMechPro.Web.Accounts;
using GearheadMechPro.Web.Api;
using GearheadMechPro.Web.Options;
using GearheadMechPro.Web.Security;
using GearheadMechPro.Web.Sessions;
using GearheadMechPro.Web.Storage;
using GearheadMechPro.Web.Workers;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

// Command line helpers for the administrator: they print and exit without starting the server
if (args.Length > 0 && args[0] is "hash-password" or "new-api-key" or "--help-tools")
{
    return RunTool(args);
}

WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    // "dotnet run" starts in the project folder, which holds wwwroot; a Windows service starts in System32 and IIS
    // in its own folder, so anywhere else the folder of the application is the content root
    ContentRootPath = Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"))
                      ? Directory.GetCurrentDirectory()
                      : AppContext.BaseDirectory
});

// A Windows service (sc.exe create ...) is told so by the host; anywhere else this does nothing
builder.Host.UseWindowsService(options => options.ServiceName = "GearheadMechProWeb");

builder.Services.Configure<GearheadWebOptions>(builder.Configuration.GetSection(GearheadWebOptions.SectionName));
GearheadWebOptions startupOptions = builder.Configuration.GetSection(GearheadWebOptions.SectionName).Get<GearheadWebOptions>()
                                    ?? new GearheadWebOptions();

builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.Limits.MaxRequestBodySize = Math.Max(1, startupOptions.Storage.MaxUploadMegabytes) * 1024 * 1024 + 1024 * 1024;
});
builder.Services.Configure<Microsoft.AspNetCore.Builder.IISServerOptions>(iis =>
{
    iis.MaxRequestBodySize = Math.Max(1, startupOptions.Storage.MaxUploadMegabytes) * 1024 * 1024 + 1024 * 1024;
});
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(form =>
{
    form.MultipartBodyLengthLimit = Math.Max(1, startupOptions.Storage.MaxUploadMegabytes) * 1024 * 1024 + 1024 * 1024;
});

builder.Services.AddSingleton<WorkspaceStore>();
builder.Services.AddSingleton<WebAccountService>();
builder.Services.AddSingleton<WorkerLocator>();
builder.Services.AddSingleton<SessionManager>();
builder.Services.AddHostedService<SessionReaper>();
builder.Services.AddHttpClient(SessionManager.HttpClientName, client => client.Timeout = Timeout.InfiniteTimeSpan)
       .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
       {
           UseProxy = false,
           PooledConnectionLifetime = TimeSpan.FromMinutes(5),
           ConnectTimeout = TimeSpan.FromSeconds(10)
       });
builder.Services.AddGearheadAuthentication(builder.Configuration);
// Sign-in and registration compute a slow password hash and are open to everyone, so each client address gets so many a minute
int signInsPerMinute = builder.Configuration.GetValue(AuthOptions.SectionName + ":" + nameof(AuthOptions.SignInAttemptsPerMinute),
                                                      new AuthOptions().SignInAttemptsPerMinute);
builder.Services.AddRateLimiter(limiter =>
{
    limiter.AddPolicy(AccountEndpoints.SignInRateLimit, context => signInsPerMinute <= 0
        ? RateLimitPartition.GetNoLimiter("")
        : RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = signInsPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));
    limiter.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new { error = "Too many attempts. Try again in a minute." }, cancellationToken);
    };
});
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(json =>
{
    json.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

// Behind a reverse proxy (IIS ARR, nginx, an Azure Application Gateway...) the scheme and the client address come
// from the X-Forwarded headers of the proxies the configuration trusts
bool forwardedHeaders = builder.Configuration.GetValue("ForwardedHeaders:Enabled", false);
if (forwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto |
                                   ForwardedHeaders.XForwardedHost;
        foreach (string proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        {
            if (IPAddress.TryParse(proxy, out IPAddress? address)) options.KnownProxies.Add(address);
        }
        if (builder.Configuration.GetValue("ForwardedHeaders:TrustAll", false))
        {
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        }
    });
}

WebApplication app = builder.Build();

if (forwardedHeaders) app.UseForwardedHeaders();
if (builder.Configuration.GetValue("Https:Redirect", false))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.Use(async (context, next) =>
{
    IHeaderDictionary headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "same-origin";
    headers["X-Frame-Options"] = "SAMEORIGIN";
    headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; " +
                                         "script-src 'self'; connect-src 'self'; frame-ancestors 'self'; base-uri 'self'; " +
                                         "form-action 'self'";
    await next();
});

app.UseGearheadApiErrors();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseAuthentication();
app.UseAuthorization();
app.UseGearheadCsrfProtection();
app.UseRateLimiter();

app.MapGet("/healthz", (WorkerLocator locator, WorkspaceStore store, SessionManager sessions) =>
{
    string? executable = locator.FindExecutable(out _);
    bool writable;
    try
    {
        string probe = Path.Combine(store.DataRoot, ".probe");
        File.WriteAllText(probe, "ok");
        File.Delete(probe);
        writable = true;
    }
    catch (Exception)
    {
        writable = false;
    }
    bool healthy = executable != null && writable;
    return Results.Json(new
    {
        status = healthy ? "Healthy" : "Unhealthy",
        workerExecutable = executable != null,
        dataRootWritable = writable,
        sessions = sessions.All.Count
    }, statusCode: healthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.MapAccountEndpoints();
app.MapSessionEndpoints();
app.MapFileEndpoints();
app.MapMcpProxyEndpoints();

WorkerLocator workerLocator = app.Services.GetRequiredService<WorkerLocator>();
string? workerPath = workerLocator.FindExecutable(out List<string> searchedPaths);
if (workerPath == null)
{
    app.Logger.LogWarning("The Gearhead Mech Pro launcher was not found; sessions cannot start until " +
                          "Gearhead:Workers:ExecutablePath names it. Searched: {Paths}", string.Join("; ", searchedPaths));
}
else app.Logger.LogInformation("Sessions run {Worker}.", workerPath);
AuthOptions authOptions = app.Services.GetRequiredService<IOptionsMonitor<AuthOptions>>().CurrentValue;
app.Logger.LogInformation("Sign-in: {Mode}. Data root: {Root}.", authOptions.Mode,
                          app.Services.GetRequiredService<WorkspaceStore>().DataRoot);
if (authOptions.Mode == AuthMode.None)
    app.Logger.LogWarning("Authentication:Mode is None: anyone who can reach this server runs Python as {User}. " +
                          "Bind it to localhost or a trusted network only.", authOptions.AnonymousUser);
if (authOptions.Mode == AuthMode.Local)
{
    WebAccountService accounts = app.Services.GetRequiredService<WebAccountService>();
    app.Logger.LogInformation("Accounts: {Where}. Create account: {Registration}.",
                              accounts.IsOnline ? "Supabase, with a copy on this server" : "on this server",
                              accounts.IsRegistrationEnabled ? "on" : "off");
    if (authOptions.Users.Count == 0 && !accounts.IsOnline && !accounts.IsRegistrationEnabled)
        app.Logger.LogWarning("Authentication:Mode is Local but no user is configured; add one with 'hash-password', or " +
                              "set Authentication:AllowRegistration.");
    if (accounts.IsRegistrationEnabled && authOptions.AllowedEmailDomains.Count == 0)
        app.Logger.LogWarning("Authentication:AllowRegistration is on for every email domain: anyone who can reach this server can " +
                              "create an account, and an account runs Python here. Set Authentication:AllowedEmailDomains.");
    else if (accounts.IsOnline && authOptions.AllowedEmailDomains.Count == 0)
        app.Logger.LogWarning("Every account of the Supabase project can sign in, also one created in the desktop application, and an " +
                              "account runs Python here. Set Authentication:AllowedEmailDomains, and keep 'Confirm email' on in Supabase.");
}

app.Run();
return 0;

static int RunTool(string[] args)
{
    switch (args[0])
    {
        case "hash-password":
        {
            string? password = args.Length > 1 ? args[1] : null;
            if (password == null)
            {
                Console.Error.Write("Password: ");
                password = ReadHidden();
            }
            if (string.IsNullOrEmpty(password))
            {
                Console.Error.WriteLine("No password was given.");
                return 1;
            }
            Console.WriteLine(SecretHasher.HashPassword(password));
            return 0;
        }
        case "new-api-key":
        {
            string key = SecretHasher.NewApiKey();
            Console.WriteLine("API key (give it to the client, it is shown only once): " + key);
            Console.WriteLine("KeyHash (put it in Authentication:ApiKeys):                " + SecretHasher.HashApiKey(key));
            return 0;
        }
        default:
            Console.WriteLine("GearheadMechPro.Web hash-password [password]   prints a PasswordHash for Authentication:Users");
            Console.WriteLine("GearheadMechPro.Web new-api-key                prints a new API key and its KeyHash");
            return 0;
    }
}

static string ReadHidden()
{
    if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
    System.Text.StringBuilder text = new();
    while (true)
    {
        ConsoleKeyInfo key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter) break;
        if (key.Key == ConsoleKey.Backspace && text.Length > 0) text.Length--;
        else if (!char.IsControl(key.KeyChar)) text.Append(key.KeyChar);
    }
    Console.Error.WriteLine();
    return text.ToString();
}
