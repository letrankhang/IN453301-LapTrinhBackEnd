using System.Text.Json;
using System.Text.Json.Serialization;
using EduHub.Api.Data;
using EduHub.Api.Domain;
using EduHub.Api.Middleware;
using EduHub.Api.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

// Serilog replaces the default logger. preserveStaticLogger lets tests start several hosts in one process.
builder.Host.UseSerilog((ctx, services, lc) =>
{
    lc.MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
        .ReadFrom.Services(services)   // the test project plugs in an in-memory sink here
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithProperty("Application", "EduHub.Api")
        .WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {SourceContext} {Message:lj}{NewLine}{Exception}");

    if (ctx.HostingEnvironment.IsDevelopment())   // show the SQL
        lc.MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Information);

    // An empty LogFile:Path turns the file sink off (containers log to the console only).
    var logPath = ctx.Configuration["LogFile:Path"];
    if (!string.IsNullOrWhiteSpace(logPath))
        lc.WriteTo.File(
            new CompactJsonFormatter(),
            Path.Combine(ctx.HostingEnvironment.ContentRootPath, logPath),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: ctx.Configuration.GetValue("LogFile:RetainedFiles", 14));
}, preserveStaticLogger: true);

// Controllers; enums travel as camelCase strings ("pending") instead of numbers.
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

// Problem Details (RFC 9457) for 400 validation errors, 500 and empty 404/405 responses.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddRouting(o => o.LowercaseUrls = true);   // Location: /api/courses/7, not /api/Courses/7

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// TODO(ch3c-T5): readiness probe: builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
}

// Convenience for dev and demo (docker compose): create or update the database, then add sample data.
// Both switches are off by default; real production applies migrations as a separate step.
// Skipped while "dotnet ef" runs this file at design time.
if (!EF.IsDesignTime)
{
    var migrate = app.Configuration.GetValue<bool>("Database:AutoMigrate");
    var seed = app.Configuration.GetValue<bool>("Database:Seed");
    if (migrate || seed)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (migrate) await db.Database.MigrateAsync();
        if (seed) await DbSeeder.SeedAsync(db);
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();
// TODO(ch3c-T2): app.UseMiddleware<CorrelationIdMiddleware>() here. It must run BEFORE request logging,
//   otherwise the request summary line has no CorrelationId.
// One summary line per HTTP request. The explicit Logger is this host's logger, not the static Log.Logger.
app.UseSerilogRequestLogging(o => o.Logger = app.Services.GetRequiredService<Serilog.ILogger>());
app.MapControllers();
// TODO(ch3c-T5): app.MapHealthChecks("/health");
app.Run();

// Lets WebApplicationFactory<Program> in the test project reach this entry point.
public partial class Program;
