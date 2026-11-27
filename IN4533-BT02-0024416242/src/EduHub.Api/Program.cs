using EduHub.Api.Endpoints;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Connection string đầy đủ (có mật khẩu) lấy từ user-secrets hoặc biến môi trường
// ConnectionStrings__EduHub, không ghi vào file trong repo.
var connectionString = builder.Configuration.GetConnectionString("EduHub")
    ?? throw new InvalidOperationException("Thiếu connection string 'EduHub'.");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapRegistrationEndpoints();

app.Run();
