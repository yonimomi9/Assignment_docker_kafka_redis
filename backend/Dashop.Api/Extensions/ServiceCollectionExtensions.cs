using System.Text;
using Dashop.Api.Infrastructure;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Middleware;
using Dashop.Api.Models;
using Dashop.Api.Repositories;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

namespace Dashop.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the app's own services. Later stages add to this method.</summary>
    public static IServiceCollection AddDashop(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DataOptions>(configuration.GetSection(DataOptions.SectionName));
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));

        // Singletons: shared by all requests (the file lock lives inside the store).
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IKafkaProducer, KafkaProducer>();
        services.AddSingleton(sp => CreateStore<User>(sp, "users.json"));
        services.AddSingleton<IUserRepository, JsonUserRepository>();
        services.AddSingleton<UsersSeeder>();
        services.AddSingleton(sp => CreateStore<Station>(sp, "stations.json"));
        services.AddSingleton<IStationRepository, JsonStationRepository>();
        services.AddSingleton<StationsSeeder>();
        services.AddSingleton(sp => CreateStore<Message>(sp, "messages.json"));
        services.AddSingleton<IMessageRepository, JsonMessageRepository>();
        services.AddSingleton<MessagesSeeder>();

        // Scoped: one per request.
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IStationService, StationService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<INotificationService, NotificationService>();

        return services;
    }

    public static IServiceCollection AddJwtAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.Key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false; // keep claim names exactly as in the token
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    NameClaimType = "unique_name",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorization();
        // A failed role or policy check answers with a 403 ProblemDetails (401 stays as it is).
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemDetailsAuthorizationHandler>();
        return services;
    }

    /// <summary>
    /// The OpenAPI document, with a "Bearer" login option added. Swagger UI reads it and shows an Authorize button,
    /// so a JWT from /api/auth/login can be pasted once and is then sent with every call.
    /// </summary>
    public static IServiceCollection AddDashopOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "The token from POST /api/auth/login. Paste only the token, without the word Bearer."
                };

                // One requirement for all endpoints. A public one (login) simply ignores the header.
                document.Security ??= [];
                document.Security.Add(new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
                return Task.CompletedTask;
            });
        });
        return services;
    }

    private static JsonFileStore<T> CreateStore<T>(IServiceProvider sp, string fileName)
    {
        var folder = sp.GetRequiredService<IOptions<DataOptions>>().Value.Path;
        var root = sp.GetRequiredService<IHostEnvironment>().ContentRootPath;
        return new JsonFileStore<T>(Path.Combine(root, folder, fileName));
    }
}
