using Dashop.Api.Dtos;

namespace Dashop.Api.Tests;

public class UserListQueryTests
{
    [Fact]
    public void Nothing_sent_means_the_defaults()
    {
        Assert.True(UserListQuery.TryCreate(null, null, null, null, null, out var query, out var error));
        Assert.Null(error);
        Assert.Equal(UserListQuery.Default, query);
        Assert.Equal(new UserSortOptions(UserSortBy.Username, SortDirection.Asc), query.Sort);
        Assert.Equal(1, query.Page);
        Assert.Equal(50, query.PageSize);
    }

    [Theory]
    [InlineData("username")]
    [InlineData("USERNAME")]
    [InlineData(" Username ")]
    public void Username_is_accepted_in_any_case(string sortBy)
    {
        Assert.True(UserSortOptions.TryParse(sortBy, "desc", out var sort, out _));
        Assert.Equal(new UserSortOptions(UserSortBy.Username, SortDirection.Desc), sort);
    }

    [Theory]
    [InlineData("firstName")] // shown in the table but has no sort arrow in the design
    [InlineData("lastName")]
    [InlineData("email")]
    [InlineData("passwordHash")]
    [InlineData("id")]
    [InlineData("0")]
    public void Any_other_sort_column_is_rejected(string sortBy)
    {
        Assert.False(UserListQuery.TryCreate(null, sortBy, null, null, null, out _, out var error));
        Assert.Contains("sortBy", error);
    }

    [Fact]
    public void A_bad_direction_is_rejected()
    {
        Assert.False(UserListQuery.TryCreate(null, "username", "up", null, null, out _, out var error));
        Assert.Contains("sortDir", error);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(50)]
    [InlineData(100)]
    public void Every_page_size_of_the_dropdown_is_accepted(int size)
    {
        Assert.True(UserListQuery.TryCreate(null, null, null, null, size, out var query, out _));
        Assert.Equal(size, query.PageSize);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(5)]
    [InlineData(51)]
    [InlineData(1000)]
    public void Any_other_page_size_is_rejected(int size)
    {
        Assert.False(UserListQuery.TryCreate(null, null, null, null, size, out _, out var error));
        Assert.Contains("pageSize", error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Page_starts_at_1(int page)
    {
        Assert.False(UserListQuery.TryCreate(null, null, null, page, null, out _, out var error));
        Assert.Contains("page", error);
    }

    [Fact]
    public void A_large_page_number_is_allowed_the_service_returns_an_empty_page()
    {
        Assert.True(UserListQuery.TryCreate(null, null, null, 999, null, out var query, out _));
        Assert.Equal(999, query.Page);
    }

    [Fact]
    public void The_search_is_trimmed_and_blank_means_no_search()
    {
        Assert.True(UserListQuery.TryCreate("  dana  ", null, null, null, null, out var query, out _));
        Assert.Equal("dana", query.Search);

        Assert.True(UserListQuery.TryCreate("   ", null, null, null, null, out var blank, out _));
        Assert.Null(blank.Search);
    }

    [Fact]
    public void A_search_longer_than_100_characters_is_rejected()
    {
        Assert.True(UserListQuery.TryCreate(new string('a', 100), null, null, null, null, out _, out _));
        Assert.False(UserListQuery.TryCreate(new string('a', 101), null, null, null, null, out _, out var error));
        Assert.Contains("100", error);
    }
}
