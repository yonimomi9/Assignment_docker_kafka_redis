using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Dashop.Api.Tests;

/// <summary>
/// Starts the real API (Program.cs: middleware, JWT, controllers, seeders) in memory, with its data folder
/// pointed at a new temp folder. The seeders fill that folder, so the real Data/users.json is never touched.
/// </summary>
public sealed class UsersApiFactory : WebApplicationFactory<Program>
{
    public string DataFolder { get; } = Path.Combine(Path.GetTempPath(), "dashop-tests-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Data:Path", DataFolder); // an absolute path wins over the content root
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (Directory.Exists(DataFolder))
        {
            Directory.Delete(DataFolder, recursive: true);
        }
    }
}

public sealed class UsersApiTests(UsersApiFactory factory) : IClassFixture<UsersApiFactory>
{
    private const string Password = "Dashop123!"; // Seed:InitialPassword in appsettings.json
    private const string AdminEmail = "israelisrael@gmail.com";
    private const string OperatorEmail = "operator@dashop.local";

    private async Task<HttpClient> ClientAs(string? email)
    {
        var client = factory.CreateClient();
        if (email is not null)
        {
            var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
            login.EnsureSuccessStatusCode();
            using var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
            var token = body.RootElement.GetProperty("token").GetString();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return client;
    }

    [Fact]
    public async Task Admin_gets_200_with_the_paged_shape_in_camelCase()
    {
        var client = await ClientAs(AdminEmail);

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal(8, root.GetProperty("totalCount").GetInt32()); // the 8 seeded users
        Assert.Equal(1, root.GetProperty("page").GetInt32());
        Assert.Equal(50, root.GetProperty("pageSize").GetInt32());
        var items = root.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(8, items.Count);
        var first = items[0];
        foreach (var name in new[] { "id", "username", "firstName", "lastName", "email", "roles" })
        {
            Assert.True(first.TryGetProperty(name, out _), $"missing {name}");
        }
        var usernames = items.Select(i => i.GetProperty("username").GetString()).ToList();
        Assert.Equal(usernames.Order(StringComparer.OrdinalIgnoreCase), usernames); // username ascending
    }

    [Fact]
    public async Task No_password_hash_anywhere_in_the_json()
    {
        var client = await ClientAs(AdminEmail);

        var json = await client.GetStringAsync("/api/users?pageSize=100");

        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("$2", json); // BCrypt hashes start with $2a$ / $2b$
    }

    [Fact]
    public async Task Search_sort_and_paging_pass_through_to_the_service()
    {
        var client = await ClientAs(AdminEmail);

        using var search = JsonDocument.Parse(await client.GetStringAsync("/api/users?search=LEVI"));
        Assert.Equal(1, search.RootElement.GetProperty("totalCount").GetInt32()); // Dana Levi

        using var page2 = JsonDocument.Parse(await client.GetStringAsync("/api/users?sortDir=desc&page=2&pageSize=10"));
        Assert.Equal(8, page2.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Empty(page2.RootElement.GetProperty("items").EnumerateArray()); // 8 users fit on page 1
    }

    [Fact]
    public async Task Operator_gets_403_problem_details()
    {
        var client = await ClientAs(OperatorEmail);

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(403, body.RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain("items", body.RootElement.ToString());
    }

    [Fact]
    public async Task No_token_gets_401()
    {
        var client = await ClientAs(null);

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("sortBy=email", "sortBy")]
    [InlineData("sortDir=up", "sortDir")]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=7", "pageSize")]
    public async Task Bad_parameters_get_400_problem_details(string queryString, string mentioned)
    {
        var client = await ClientAs(AdminEmail);

        var response = await client.GetAsync("/api/users?" + queryString);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains(mentioned, body.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task The_real_data_folder_is_not_used()
    {
        await (await ClientAs(AdminEmail)).GetAsync("/api/users");

        Assert.True(File.Exists(Path.Combine(factory.DataFolder, "users.json")));
    }
}
