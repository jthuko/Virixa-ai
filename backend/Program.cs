using System.Threading.RateLimiting;
using Virixa.Api.Development;
using Microsoft.AspNetCore.Identity;
using Virixa.Api.Models.Automation;
using Microsoft.EntityFrameworkCore;
using Virixa.Api.Data;
using Virixa.Api.Usage;

var uatCommand = args is ["--leadops-uat", "check" or "initialize" or "rotate" or "reset" or "plan-reset" or "benchmark" or "verify-rotation"] ? args[1] : null;
if (args.Contains("--leadops-uat") && uatCommand is null) throw new ArgumentException("Invalid UAT command.");
var builder = WebApplication.CreateBuilder(uatCommand is null ? args : []);

builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<UsageAccounting>();
builder.Services.AddSingleton<LeadOpsAdmissionThrottle>();
builder.Services.AddScoped<PaidEntitlements>();
builder.Services.AddHostedService<ReservationRecovery>();
builder.Services.AddHostedService<LeadOpsApprovalWork>();
builder.Services.AddHostedService<LeadOpsScheduler>();

builder.Services.AddIdentity<Account, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<AppDbContext>();

var cookiePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "Virixa.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookiePolicy;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(5));
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-Token";
    options.Cookie.Name = "Virixa.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookiePolicy;
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("LeadIntake", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy("CredentialAttempts", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1)
        }));
});

builder.Services.AddCors(options =>
{
    if (!builder.Environment.IsDevelopment()) return;

    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(
                "http://localhost:3000",
                "http://127.0.0.1:3000",
                "http://localhost:3002",
                "http://127.0.0.1:3002")
              .AllowAnyHeader()
              .AllowAnyMethod().AllowCredentials();
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddHttpClient("LocalN8n", client =>
    {
        client.BaseAddress = new Uri(builder.Configuration["N8n:BaseUrl"] ?? "http://localhost:5678");
        client.Timeout = TimeSpan.FromSeconds(3);
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
}

if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("LeadOps:EnableDevelopmentAiStub")
    && builder.Configuration.GetValue<bool>("LeadOps:EnableValidationEntitlements")
    && new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(builder.Configuration.GetConnectionString("DefaultConnection")) is
        { InitialCatalog: "VirixaAI_Validation", DataSource: "localhost", IntegratedSecurity: true })
    builder.Services.AddSingleton<ILeadOpsAiSimulator, DevelopmentLeadOpsAiSimulator>();

if (LeadOpsOrchestration.Configured(builder.Configuration))
{
    builder.Services.AddHttpClient("PrivateLeadOpsN8n").ConfigurePrimaryHttpMessageHandler(
        () => new HttpClientHandler { AllowAutoRedirect = false });
    builder.Services.AddSingleton<ILeadOpsOrchestrationProvider, PrivateN8nProvider>();
    builder.Services.AddHostedService<LeadOpsOrchestration>();
}

await using var app = builder.Build();
if (uatCommand is not null)
{
    await LeadOpsTestEnvironment.Run(app, uatCommand, CancellationToken.None);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    app.MapGet("/Health/n8n", async (IHttpClientFactory clients, CancellationToken cancellationToken) =>
    {
        try
        {
            using var response = await clients.CreateClient("LocalN8n")
                .GetAsync("/healthz", cancellationToken);
            var health = response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<N8nHealth>(cancellationToken: cancellationToken)
                : null;
            return health?.Status == "ok"
                ? Results.Ok(new { status = "ok" })
                : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
        catch (Exception error) when (error is HttpRequestException or System.Text.Json.JsonException
            || error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }
    });
}

app.UseHttpsRedirection();
if (app.Environment.IsDevelopment()) app.UseCors("FrontendPolicy");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

internal sealed record N8nHealth(string Status);
