using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Dashop.Api.Extensions;
using Dashop.Api.Infrastructure;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dashop.Api.Tests;

/// <summary>
/// The real authentication and authorization pipeline on a small web host with one test-only Admin endpoint
/// (it lives here, not in the API). Real tokens, real HTTP calls on a free local port.
/// </summary>
public sealed class ForbiddenResponseTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private TokenService _tokens = null!;

    public async Task InitializeAsync()
    {
        var settings = new Dictionary<string, string?> { ["Jwt:Key"] = "test-only-secret-key-0123456789-abcdefghij" };
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddJwtAuth(builder.Configuration);

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapGet("/admin-only", () => "ok").RequireAuthorization(p => p.RequireRole(Roles.Admin));
        await _app.StartAsync();

        var address = _app.Urls.First();
        _client = new HttpClient { BaseAddress = new Uri(address) };
        _tokens = new TokenService(Options.Create(new JwtOptions { Key = settings["Jwt:Key"]! }), TimeProvider.System);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    private HttpRequestMessage CallAs(string? role)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/admin-only");
        if (role is not null)
        {
            var user = new User(1, "u", "A", "B", "a@b.c", "hash", [role], []);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.Create(user).Token);
        }
        return request;
    }

    [Fact]
    public async Task Operator_gets_403_with_a_ProblemDetails_body()
    {
        var response = await _client.SendAsync(CallAs(Roles.Operator));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(403, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("You do not have permission to do this.", body.RootElement.GetProperty("title").GetString());
        Assert.Equal("/admin-only", body.RootElement.GetProperty("instance").GetString());
    }

    [Fact]
    public async Task Admin_gets_through()
    {
        var response = await _client.SendAsync(CallAs(Roles.Admin));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task No_token_is_still_a_plain_401()
    {
        var response = await _client.SendAsync(CallAs(null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
