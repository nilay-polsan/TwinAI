using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Twin.Application;
using Twin.Infrastructure;
using Twin.Web.Api;

var builder = WebApplication.CreateBuilder(args);

// Spec 0027: the framework's request lines ("Request starting ... /api/scenarios/<id>/assistant") carry the path and with it the scenario id;
// information level of this category is dropped, warnings and errors still go out.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SimulateUseCase>();
builder.Services.AddSingleton<LoanScheduleUseCase>();
builder.Services.AddSingleton<LoanAgingUseCase>();
builder.Services.AddSingleton<LoanPrepaymentUseCase>();
builder.Services.AddScoped<SaveScenarioUseCase>();
builder.Services.AddScoped<ScenarioQueries>();
builder.Services.AddScoped<SaveLoanScenarioUseCase>();
builder.Services.AddScoped<LoanScenarioQueries>();
builder.Services.AddScoped<CompareScenariosUseCase>();
builder.Services.AddSingleton(new AssistantOptions(TimeSpan.FromSeconds(builder.Configuration.GetValue("Assistant:TimeoutSeconds", 10))));
builder.Services.AddScoped<AskAssistantUseCase>();
builder.Services.AddScoped<AskComparisonAssistantUseCase>();
builder.Services.AddSingleton<DummyPasswordCheck>();

// Spec 0012: one request body limit for the whole API (16 KiB unless set); zero, a negative or a non-numeric value stops the start.
var maxRequestBodyBytes = builder.Configuration.GetValue("Http:MaxRequestBodyBytes", 16384L);
if (maxRequestBodyBytes <= 0)
{
    throw new InvalidOperationException("Http:MaxRequestBodyBytes must be a positive number of bytes.");
}

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();

// Spec 0005: outside development the cookies are always Secure, also when a TLS-terminating proxy hands the app a plain-HTTP request.
var cookieSecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.Name = "twin.csrf";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = cookieSecurePolicy;
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "twin.session";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = cookieSecurePolicy;
        o.ExpireTimeSpan = TimeSpan.FromMinutes(builder.Configuration.GetValue("Auth:SessionMinutes", 60));
        o.SlidingExpiration = true;

        // Every request checks the cookie's security stamp: sign-out and password changes revoke it server-side (spec 0005).
        o.Events.OnValidatePrincipal = SessionValidation.ValidateAsync;

        // An API never redirects: an expired or missing session is a plain 401 (the SPA shows the login screen).
        o.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        o.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Default-deny: every endpoint needs a signed-in user unless it opts out with AllowAnonymous.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePages();

// Spec 0026 (B-27): in Development the framework's own 400 for a body it cannot bind (bad JSON, an empty body) reaches the developer exception page and
// comes back with the exception, the request headers (CSRF token, cookies) and the path. It is the client's mistake, not an unexpected error: it gets the
// same detail-free answer Production gives (the status code only; UseStatusCodePages above writes the body). Other exceptions keep the exception page.
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        try
        {
            await next();
        }
        catch (BadHttpRequestException exception) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = exception.StatusCode;
        }
    });
}
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers.ContentSecurityPolicy = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.Headers.CacheControl = "no-store";
    }

    await next();
});

// Before static files, sign-in and the CSRF check: an oversized request is refused for its size alone (spec 0012).
app.UseRequestBodyLimit(maxRequestBodyBytes);

app.UseDefaultFiles();
app.UseStaticFiles();

// Explicit routing AFTER static files: the minimal-hosting default selects the endpoint at the start of the pipeline,
// and the SPA fallback would then answer /assets/*.js with index.html before the files were looked at.
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapApi();
// Neither /api/... nor a path that names a file (a dot in its last segment) falls back to the app: a missing
// /assets/old-hash.js must answer 404, not HTML (spec 0006, B-9).
app.MapFallbackToFile("{*path:regex(^(?!api(/|$))(?!.*\\.(?!.*/)).*$)}", "index.html").AllowAnonymous();

await app.Services.InitializeDatabaseAsync();
_ = app.Services.GetRequiredService<DummyPasswordCheck>(); // the dummy password hash is made now, not on the first sign-in
app.Run();

// Needed by WebApplicationFactory<Program> in the integration tests.
public partial class Program;
