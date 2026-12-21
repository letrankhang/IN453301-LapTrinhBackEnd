using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EduHub.Api.Caching;
using EduHub.Api.Data;
using EduHub.Api.Diagnostics;
using EduHub.Api.Domain;
using EduHub.Api.FakeWeather;
using EduHub.Api.Middleware;
using EduHub.Api.Services;
using EduHub.Api.Weather;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.IdentityModel.Tokens;
using Polly;
using Scalar.AspNetCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// Controllers; enums travel as camelCase strings ("pending") instead of numbers.
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

// Problem Details (RFC 9457) for 400 validation errors, 401/403/404 status pages and 500.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddRouting(o => o.LowercaseUrls = true);   // Location: /api/courses/7, not /api/Courses/7

// Database. The interceptor counts SQL commands so that smoke.sh can prove a cache hit runs no SQL.
builder.Services.AddSingleton<SqlCommandCounter>();
builder.Services.AddDbContext<AppDbContext>((sp, opt) => opt
    .UseNpgsql(cfg.GetConnectionString("Default"))
    .AddInterceptors(sp.GetRequiredService<SqlCommandCounter>()));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

// ---- ch3b-T1 / T2: caching -------------------------------------------------------------------
builder.Services.AddMemoryCache();                                        // IMemoryCache in the app's RAM (given)
builder.Services.AddSingleton<ICourseCache, CourseCache>();               // singleton: it only uses singleton caches (given)
builder.Services.AddStackExchangeRedisCache(o =>                          // IDistributedCache in Redis
{
    // Fail fast when Redis is down: CourseCache then uses the database instead of waiting for timeouts.
    var redis = ConfigurationOptions.Parse(cfg["Redis:ConnectionString"] ?? "localhost:6379");
    redis.AbortOnConnectFail = false;
    redis.ConnectTimeout = 1000;
    redis.BacklogPolicy = BacklogPolicy.FailFast;
    o.ConfigurationOptions = redis;
    o.InstanceName = "eduhub:";
});

// ---- ch3b-T3: Output Caching -----------------------------------------------------------------
builder.Services.AddOutputCache(o => o.AddPolicy(CachePolicies.Catalog, p => p
    .Expire(TimeSpan.FromSeconds(60))
    .Tag(CachePolicies.CoursesTag)
    .SetVaryByHeader("Origin")));   // the CORS headers depend on the Origin

// ---- ch3b-T4: typed HttpClient + resilience --------------------------------------------------
var weather = cfg.GetSection("Weather");
builder.Services.AddHttpClient<WeatherClient>(client =>
    {
        client.BaseAddress = new Uri(weather["BaseUrl"]!);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("EduHub/1.0");
    })
    .AddStandardResilienceHandler(o =>
    {
        o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(weather.GetValue<double>("AttemptTimeoutSeconds"));
        o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(weather.GetValue<double>("TotalTimeoutSeconds"));

        o.Retry.MaxRetryAttempts = weather.GetValue<int>("MaxRetryAttempts");
        o.Retry.Delay = TimeSpan.FromMilliseconds(weather.GetValue<double>("RetryDelayMs"));
        o.Retry.BackoffType = DelayBackoffType.Exponential;
        o.Retry.UseJitter = true;
        o.Retry.DisableForUnsafeHttpMethods();   // never repeat a POST

        o.CircuitBreaker.FailureRatio = 0.5;
        o.CircuitBreaker.MinimumThroughput = weather.GetValue<int>("CircuitMinimumThroughput");
        o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(weather.GetValue<double>("CircuitSamplingSeconds"));
        o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(weather.GetValue<double>("CircuitBreakSeconds"));
    });
if (builder.Environment.IsDevelopment())
    builder.Services.AddSingleton<FakeWeatherState>();         // local stand-in for the weather API (given)

// ---- ch3b-T5: Identity + JWT -----------------------------------------------------------------
builder.Services.AddIdentityCore<ApplicationUser>(o =>
    {
        o.Password.RequiredLength = 8;
        o.User.RequireUniqueEmail = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();
builder.Services.AddScoped<ITokenService, TokenService>();

var jwtSecret = cfg["Jwt:SecretKey"] ?? "";
if (string.IsNullOrWhiteSpace(jwtSecret) && !EF.IsDesignTime)
    throw new InvalidOperationException("Jwt:SecretKey is not configured (use an environment variable or user-secrets).");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = cfg["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = cfg["Jwt:Audience"],
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew = TimeSpan.FromMinutes(1),
    });
builder.Services.AddAuthorization();

// ---- ch3b-T6: authorization policies + CORS (needs T5) ----------------------------------
// TODO(ch3b-T6): builder.Services.AddAuthorizationBuilder()
//   .AddPolicy(AuthPolicies.AdminOnly, p => p.RequireRole(IdentitySeeder.AdminRole))
//   .AddPolicy(AuthPolicies.CanDeleteCourses, p => p.RequireClaim(IdentitySeeder.PermissionClaim, IdentitySeeder.CoursesDeletePermission));
// TODO(ch3b-T6): builder.Services.AddCors(o => o.AddPolicy(AuthPolicies.CorsFrontend, p => p.WithOrigins(<Cors:AllowedOrigins from appsettings>)
//   .AllowAnyHeader().AllowAnyMethod())). Exact origins only (the IN4529 front-end runs on http://localhost:5173): never AllowAnyOrigin.

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
    app.MapDiagnostics();             // /api/diagnostics/cache (used by scripts/smoke.sh)
    app.MapFakeWeather();             // /fake-weather/... (local stand-in for Open-Meteo)
}

// Development convenience: create or update the database, then add sample data.
// Skipped while "dotnet ef" runs this file at design time; production applies migrations as a separate step.
if (app.Environment.IsDevelopment() && !EF.IsDesignTime)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db);
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, cfg);
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseMiddleware<RequestTimingMiddleware>();
// TODO(ch3b-T6): app.UseCors(AuthPolicies.CorsFrontend);   // first, so even a 401 carries the CORS headers
app.UseAuthentication();                  // "who are you?"
app.UseAuthorization();                   // "what may you do?"  (always after UseAuthentication)
app.UseOutputCache();                     // after CORS and authorization
app.MapControllers();
app.Run();
