using Dashop.Api.Extensions;
using Dashop.Api.Infrastructure;
using Dashop.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDashop(builder.Configuration);
builder.Services.AddJwtAuth(builder.Configuration);

var app = builder.Build();

// Create sample data files on first run.
await app.Services.GetRequiredService<UsersSeeder>().SeedAsync();
await app.Services.GetRequiredService<StationsSeeder>().SeedAsync();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
