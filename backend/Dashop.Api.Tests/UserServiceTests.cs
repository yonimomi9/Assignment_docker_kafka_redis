using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services;

namespace Dashop.Api.Tests;

public class UserServiceTests
{
    private static User Make(int id, string username, string first = "First", string last = "Last") =>
        new(id, username, first, last, $"{username}@dashop.local", "secret-hash", [Roles.Operator], ["Campus"]);

    private static UserService Create(params User[] users) => new(new FakeUserRepository(users));

    private static UserListQuery Query(string? search = null, string? sortBy = null, string? sortDir = null, int? page = null, int? pageSize = null)
    {
        Assert.True(UserListQuery.TryCreate(search, sortBy, sortDir, page, pageSize, out var query, out var error), error);
        return query;
    }

    /// <summary>25 users named user01 ... user25, with ids in a mixed order.</summary>
    private static UserService TwentyFive() =>
        Create(Enumerable.Range(1, 25).Select(i => Make(100 - i, $"user{i:00}")).Reverse().ToArray());

    private static List<string> Names(PagedResult<UserDto> result) => result.Items.Select(u => u.Username).ToList();

    // Search

    [Fact]
    public async Task Search_looks_in_username_first_name_and_last_name_ignoring_case()
    {
        var service = Create(
            Make(1, "dana", "Dana", "Levi"),
            Make(2, "eli", "Eli", "Cohen"),
            Make(3, "maya", "Maya", "Barak"),
            Make(4, "noam", "Noam", "Shani"));

        Assert.Equal(["dana"], Names(await service.GetUsersAsync(Query(search: "DAN"))));   // username
        Assert.Equal(["eli"], Names(await service.GetUsersAsync(Query(search: "coh"))));    // last name
        Assert.Equal(["maya"], Names(await service.GetUsersAsync(Query(search: "Maya"))));  // first name
        Assert.Equal(["dana", "maya", "noam"], Names(await service.GetUsersAsync(Query(search: "a")))); // not eli cohen
    }

    [Fact]
    public async Task Search_does_not_look_in_email_roles_or_segments()
    {
        var service = Create(Make(1, "dana", "Dana", "Levi"));

        Assert.Empty((await service.GetUsersAsync(Query(search: "dashop.local"))).Items);
        Assert.Empty((await service.GetUsersAsync(Query(search: "Operator"))).Items);
        Assert.Empty((await service.GetUsersAsync(Query(search: "Campus"))).Items);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_search_returns_everyone(string? search)
    {
        var result = await Create(Make(1, "a"), Make(2, "b"), Make(3, "c")).GetUsersAsync(Query(search: search));

        Assert.Equal(3, result.TotalCount);
        Assert.Equal(3, result.Items.Count);
    }

    [Fact]
    public async Task Search_with_no_match_gives_an_empty_page_and_total_zero()
    {
        var result = await Create(Make(1, "a")).GetUsersAsync(Query(search: "zzz"));

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
    }

    // Sort

    [Fact]
    public async Task Default_sort_is_username_ascending_ignoring_case()
    {
        var result = await Create(Make(1, "charlie"), Make(2, "Bravo"), Make(3, "alpha")).GetUsersAsync(UserListQuery.Default);

        Assert.Equal(["alpha", "Bravo", "charlie"], Names(result));
    }

    [Fact]
    public async Task Username_descending()
    {
        var result = await Create(Make(1, "b"), Make(2, "c"), Make(3, "a")).GetUsersAsync(Query(sortBy: "username", sortDir: "desc"));

        Assert.Equal(["c", "b", "a"], Names(result));
    }

    [Fact]
    public async Task Equal_usernames_are_ordered_by_id_in_both_directions()
    {
        var service = Create(Make(3, "same"), Make(1, "same"), Make(2, "same"));

        Assert.Equal([1, 2, 3], (await service.GetUsersAsync(Query(sortDir: "asc"))).Items.Select(u => u.Id));
        Assert.Equal([1, 2, 3], (await service.GetUsersAsync(Query(sortDir: "desc"))).Items.Select(u => u.Id));
    }

    // Paging

    [Fact]
    public async Task First_page_has_page_size_rows_and_the_full_total()
    {
        var result = await TwentyFive().GetUsersAsync(Query(page: 1, pageSize: 10));

        Assert.Equal(Enumerable.Range(1, 10).Select(i => $"user{i:00}"), Names(result));
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(1, result.Page);
        Assert.Equal(10, result.PageSize);
    }

    [Fact]
    public async Task Last_page_can_be_partial()
    {
        var result = await TwentyFive().GetUsersAsync(Query(page: 3, pageSize: 10));

        Assert.Equal(["user21", "user22", "user23", "user24", "user25"], Names(result));
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(3, result.Page);
    }

    [Fact]
    public async Task A_page_after_the_end_is_empty_but_keeps_the_total()
    {
        var result = await TwentyFive().GetUsersAsync(Query(page: 4, pageSize: 10));

        Assert.Empty(result.Items);
        Assert.Equal(25, result.TotalCount);
        Assert.Equal(4, result.Page);
    }

    [Fact]
    public async Task Default_page_size_is_50_so_everyone_fits_on_page_1()
    {
        var result = await TwentyFive().GetUsersAsync(UserListQuery.Default);

        Assert.Equal(25, result.Items.Count);
        Assert.Equal(50, result.PageSize);
    }

    // Together

    [Fact]
    public async Task Search_then_sort_then_page_and_the_total_counts_only_matches()
    {
        // 25 users; "user1" matches user10..user19 (10 users). Descending: user19, user18, ...
        var result = await TwentyFive().GetUsersAsync(Query(search: "USER1", sortDir: "desc", page: 1, pageSize: 10));
        Assert.Equal(10, result.TotalCount);
        Assert.Equal(Enumerable.Range(10, 10).Reverse().Select(i => $"user{i:00}"), Names(result));

        var second = await TwentyFive().GetUsersAsync(Query(search: "user2", page: 1, pageSize: 10));
        Assert.Equal(6, second.TotalCount); // user20 .. user25
    }

    // The DTO

    [Fact]
    public async Task The_result_never_contains_the_password_hash()
    {
        var result = await Create(Make(1, "dana")).GetUsersAsync(UserListQuery.Default);
        var json = System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));

        Assert.DoesNotContain("secret-hash", json);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class FakeUserRepository(IEnumerable<User> users) : IUserRepository
    {
        private readonly List<User> _users = [.. users];

        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Email == email));

        public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<User>>(_users);
    }
}
