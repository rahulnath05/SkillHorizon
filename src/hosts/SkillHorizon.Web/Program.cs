using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SkillHorizon.Hosting;
using SkillHorizon.Web;

var builder = WebApplication.CreateBuilder(args);
var options = builder.BindSkillHorizonOptions();
if (string.IsNullOrWhiteSpace(options.ApiUrl))
    throw new InvalidOperationException("SkillHorizon:ApiUrl is required.");
if (string.IsNullOrWhiteSpace(options.LearningUrl))
    throw new InvalidOperationException("SkillHorizon:LearningUrl is required.");
if (string.IsNullOrWhiteSpace(options.DomainConnectionString))
    throw new InvalidOperationException("SkillHorizon:DomainConnectionString is required.");

builder.AddSkillHorizonTelemetry("skillhorizon-web");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(options.DomainConnectionString));
builder.Services.AddSingleton<WorkforceSignInStore>();
builder.Services.AddSkillHorizonSecrets();
builder.Services.AddSkillHorizonIdentity(options);
builder.Services.AddAntiforgery(antiforgery =>
{
    antiforgery.HeaderName = "RequestVerificationToken";
    antiforgery.Cookie.Name = "skillhorizon.antiforgery";
    antiforgery.Cookie.HttpOnly = true;
    antiforgery.Cookie.SameSite = SameSiteMode.Lax;
    antiforgery.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddAuthorization();
builder.Services.AddSittingLimits(builder.Configuration);

// Slice 20.4. With more than one web replica, the session cookie and the form
// tokens must open on whichever replica gets the next request, so the keys
// that protect them live in one shared place.
var keysPath = builder.Configuration["SkillHorizon:DataProtectionKeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    builder.Services.AddDataProtection()
        .SetApplicationName("skillhorizon-web")
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

var authentication = builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(cookie =>
    {
        cookie.Cookie.Name = "skillhorizon.session";
        cookie.Cookie.HttpOnly = true;
        cookie.Cookie.SameSite = SameSiteMode.Lax;
        cookie.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        cookie.LoginPath = "/signin";
        cookie.ExpireTimeSpan = TimeSpan.FromHours(8);
        cookie.SlidingExpiration = true;
    });

if (!string.IsNullOrWhiteSpace(options.Oidc.Authority))
{
    var clientSecret = new ConfigurationSecretStore(builder.Configuration)
        .GetRequiredAsync(options.Oidc.ClientSecretName, CancellationToken.None)
        .GetAwaiter()
        .GetResult();
    authentication.AddOpenIdConnect(oidc =>
    {
        oidc.Authority = options.Oidc.Authority;
        oidc.ClientId = options.Oidc.ClientId;
        oidc.ClientSecret = clientSecret;
        oidc.ResponseType = "code";
        oidc.CallbackPath = options.Oidc.CallbackPath;
        oidc.SaveTokens = true;
        oidc.GetClaimsFromUserInfoEndpoint = true;
        oidc.MapInboundClaims = false;
        oidc.Scope.Add("profile");
    });
}

builder.Services.AddHttpClient<CoreApiClient>((serviceProvider, client) =>
{
    var apiUrl = serviceProvider.GetRequiredService<IOptions<SkillHorizonOptions>>().Value.ApiUrl;
    client.BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/");
    // Lesson generation can call Gemini on the API for several minutes.
    client.Timeout = TimeSpan.FromMinutes(10);
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
{
    PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    MaxConnectionsPerServer = 512
});
builder.Services.AddHttpClient<LearningApiClient>((serviceProvider, client) =>
{
    var learningUrl = serviceProvider.GetRequiredService<IOptions<SkillHorizonOptions>>().Value.LearningUrl;
    client.BaseAddress = new Uri(learningUrl.TrimEnd('/') + "/");
    // Each call sets its own timeout (LearningApiClient), so an upload can run longer than a read.
    client.Timeout = Timeout.InfiniteTimeSpan;
}).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
{
    PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    MaxConnectionsPerServer = 512
});
builder.Services.AddHealthChecks();

var app = builder.Build();
_ = app.Services.GetRequiredService<IIdentityProvider>();
app.UseSkillHorizonRequestLogging();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapHealthChecks("/health");
app.MapSkillHorizonShell();
app.Run();

public partial class Program;
