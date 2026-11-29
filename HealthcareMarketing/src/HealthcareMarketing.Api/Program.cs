using HealthcareMarketing.Api.Data;
using HealthcareMarketing.Api.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString =
    builder.Configuration.GetConnectionString("MarketingDb") ?? "Data Source=marketing.db";

var usePostgres =
    connectionString.StartsWith("postgres", StringComparison.OrdinalIgnoreCase) ||
    connectionString.StartsWith("Host=", StringComparison.OrdinalIgnoreCase) ||
    connectionString.StartsWith("Server=", StringComparison.OrdinalIgnoreCase);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (usePostgres)
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

builder.Services.AddCors(options =>
{
    var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
        ?? ["http://localhost:5100", "https://localhost:7100"];

    options.AddPolicy("WebApp", policy => policy
        .WithOrigins(origins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("WebApp");

app.MapHealthcareApi();

app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "MediVantage API",
    utc = DateTime.UtcNow
}));

app.Run();
