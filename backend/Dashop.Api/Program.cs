using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Dashop.Api.Extensions;
using Dashop.Api.Infrastructure;
using Dashop.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Same JSON rules as the data files: enums as words ("Blocked"), Hebrew readable.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});
builder.Services.AddOpenApi();
builder.Services.AddDashop(builder.Configuration);
builder.Services.AddJwtAuth(builder.Configuration);

var app = builder.Build();

// Create the Kafka producer now, so a missing Kafka setting stops the app at startup, not at the first send.
app.Services.GetRequiredService<IKafkaProducer>();

// Create sample data files on first run.
await app.Services.GetRequiredService<UsersSeeder>().SeedAsync();
await app.Services.GetRequiredService<StationsSeeder>().SeedAsync();
await app.Services.GetRequiredService<MessagesSeeder>().SeedAsync();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Lets the integration tests (WebApplicationFactory<Program>) start this exact app.
public partial class Program;
