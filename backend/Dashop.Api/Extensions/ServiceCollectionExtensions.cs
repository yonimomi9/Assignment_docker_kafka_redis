using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dashop.Api.Infrastructure;
using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Middleware;
using Dashop.Api.Models;
using Dashop.Api.Repositories;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using StackExchange.Redis;

namespace Dashop.Api.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Where the live-toast hub listens. Also the only path where a token in the URL is accepted.</summary>
    public const string HubPath = "/hubs/notifications";

    /// <summary>Registers the app's own services. Later stages add to this method.</summary>
    public static IServiceCollection AddDashop(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DataOptions>(configuration.GetSection(DataOptions.SectionName));
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.Configure<KafkaOptions>(configuration.GetSection(KafkaOptions.SectionName));
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));

        AddDashopDatabase(services, configuration);

        // Singletons: shared by all requests (the file lock lives inside the store).
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IKafkaProducer, KafkaProducer>();
        services.AddSingleton<IConnectionMultiplexer>(sp => CreateRedisConnection(sp));
        services.AddSingleton<INotificationRepository, RedisNotificationRepository>();
        services.AddSingleton(sp => CreateStore<User>(sp, "users.json")); // only read, for the one-time import
        services.AddSingleton<IUserRepository, MySqlUserRepository>();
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

        // The one background worker: Kafka -> Redis.
        services.AddHostedService<NotificationConsumer>();

        return services;
    }

    /// <summary>
    /// SignalR with the same JSON rules as the REST API (camelCase names, enums as words), and a Redis backplane:
    /// every replica publishes each push to a Redis channel and listens to it, so a push made by one replica reaches the
    /// browsers connected to ALL replicas. The Redis address is the same one the repository uses (Redis__ConnectionString).
    /// </summary>
    public static IServiceCollection AddDashopSignalR(this IServiceCollection services, IConfiguration configuration)
    {
        var address = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>()?.ConnectionString;

        services.AddSignalR()
            .AddJsonProtocol(options =>
            {
                options.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            })
            .AddStackExchangeRedis(options =>
            {
                options.Configuration = BuildRedisConfiguration(address);
                // Every channel this app uses in Redis starts with this, so they are easy to find (PUBSUB CHANNELS dashop:*).
                options.Configuration.ChannelPrefix = RedisChannel.Literal("dashop:signalr:");
            });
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

                // A browser WebSocket cannot send an Authorization header, so SignalR puts the token in the URL
                // (?access_token=...). We accept that ONLY on the hub path; every other endpoint still needs the header.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(HubPath))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    }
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

    /// <summary>A factory, not a scoped DbContext: the repositories are singletons.</summary>
    private static void AddDashopDatabase(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Dashop");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:Dashop must be set (env var ConnectionStrings__Dashop).");
        }

        services.AddDbContextFactory<DashopDbContext>(options => options.UseMySQL(connectionString));
    }

    /// <summary>
    /// The one shared Redis connection. It does not throw when Redis is down: it keeps retrying in the background,
    /// so the API starts anyway and a call fails fast (a few seconds at most) instead of hanging.
    /// </summary>
    private static ConnectionMultiplexer CreateRedisConnection(IServiceProvider sp) =>
        ConnectionMultiplexer.Connect(BuildRedisConfiguration(sp.GetRequiredService<IOptions<RedisOptions>>().Value.ConnectionString));

    /// <summary>The Redis settings shared by the repository and the SignalR backplane: the address comes from the environment.</summary>
    private static ConfigurationOptions BuildRedisConfiguration(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new InvalidOperationException("Redis:ConnectionString must be set (env var Redis__ConnectionString).");
        }

        var config = ConfigurationOptions.Parse(address);
        config.AbortOnConnectFail = false;  // start even if Redis is down
        config.ConnectTimeout = 2000;       // ms to wait while connecting
        config.AsyncTimeout = 2000;         // ms one command may take before it fails
        config.SyncTimeout = 2000;

        // "localhost" on Windows is tried as ::1 first, but Docker publishes Redis on IPv4 only, so the connection never
        // opens (same trap as with Kafka). Use the IPv4 loopback instead. Other names (like "redis" in Docker) stay.
        for (var i = 0; i < config.EndPoints.Count; i++)
        {
            if (config.EndPoints[i] is DnsEndPoint { Host: "localhost" } local)
            {
                config.EndPoints[i] = new IPEndPoint(IPAddress.Loopback, local.Port);
            }
        }

        return config;
    }

    private static JsonFileStore<T> CreateStore<T>(IServiceProvider sp, string fileName)
    {
        var folder = sp.GetRequiredService<IOptions<DataOptions>>().Value.Path;
        var root = sp.GetRequiredService<IHostEnvironment>().ContentRootPath;
        return new JsonFileStore<T>(Path.Combine(root, folder, fileName));
    }
}
