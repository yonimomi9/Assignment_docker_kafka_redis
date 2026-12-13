using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Dashop.Api.Extensions;
using Dashop.Api.Infrastructure;
using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Middleware;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Same JSON rules as the data files: enums as words ("Blocked"), Hebrew readable.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});
builder.Services.AddDashopOpenApi();
builder.Services.AddDashop(builder.Configuration);
builder.Services.AddJwtAuth(builder.Configuration);
builder.Services.AddDashopSignalR(builder.Configuration);

var app = builder.Build();

// Create the Kafka producer now, so a missing Kafka setting stops the app at startup, not at the first send.
app.Services.GetRequiredService<IKafkaProducer>();
app.Services.GetRequiredService<INotificationRepository>(); // creates the Redis connection now (a wrong setting fails at start)

// Create or update the MySQL tables before anything reads them.
await using (var db = await app.Services.GetRequiredService<IDbContextFactory<DashopDbContext>>().CreateDbContextAsync())
{
    await db.Database.MigrateAsync();
}

// Fill the empty users table and create the sample data files on first run.
await app.Services.GetRequiredService<UsersSeeder>().SeedAsync();
await app.Services.GetRequiredService<StationsSeeder>().SeedAsync();
await app.Services.GetRequiredService<MessagesSeeder>().SeedAsync();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    // The page at /swagger. It reads the JSON above. Development only: it shows every endpoint to anyone who asks.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Dashop API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>(ServiceCollectionExtensions.HubPath);

app.Run();

// Lets the integration tests (WebApplicationFactory<Program>) start this exact app.
public partial class Program;
