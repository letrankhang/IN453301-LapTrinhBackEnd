using EduHub.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// TODO(ch3a-T1): AddControllers and make enums travel as camelCase strings
//   (JsonStringEnumConverter with JsonNamingPolicy.CamelCase), so a status looks like "pending".
// TODO(ch3a-T1): AddProblemDetails() and AddOpenApi(); optional: AddRouting(o => o.LowercaseUrls = true).
// TODO(ch3a-T1): AddDbContext<AppDbContext> with UseNpgsql(builder.Configuration.GetConnectionString("Default")).
// TODO(ch3a-T1): register DI services: IClock -> SystemClock (Singleton);
//   ICourseRepository -> CourseRepository, ICourseService, IMemberService, IRegistrationService (Scoped).

var app = builder.Build();

// TODO(ch3a-T1): in Development only: MapOpenApi() and MapScalarApiReference().
// TODO(ch3a-T1): in Development and when !EF.IsDesignTime: create a scope, get AppDbContext,
//   await db.Database.MigrateAsync() and await DbSeeder.SeedAsync(db).
//   (EF.IsDesignTime keeps "dotnet ef migrations add" from running the seeder.)
//   Write this block now but keep it commented out until T3 is done: without tables the seeder fails at start-up.
// TODO(ch3a-T1): pipeline: UseExceptionHandler, UseStatusCodePages, UseMiddleware<RequestTimingMiddleware>, MapControllers.

app.Run();
