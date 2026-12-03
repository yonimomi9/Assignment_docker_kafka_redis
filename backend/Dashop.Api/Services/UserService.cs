using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _users;

    public UserService(IUserRepository users)
    {
        _users = users;
    }

    public async Task<PagedResult<UserDto>> GetUsersAsync(UserListQuery query, CancellationToken ct = default)
    {
        var all = await _users.GetAllAsync(ct);

        // 1. filter, 2. count, 3. sort, 4. cut out one page.
        var matching = all.Where(u => u.Matches(query.Search)).ToList();
        var items = Sort(matching, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(UserDto.From)
            .ToList();

        return new PagedResult<UserDto>(items, matching.Count, query.Page, query.PageSize);
    }

    /// <summary>Equal values keep a steady order by id, so a row never jumps between pages.</summary>
    private static IEnumerable<User> Sort(IEnumerable<User> users, UserSortOptions sort)
    {
        var ordered = sort.Direction == SortDirection.Asc
            ? users.OrderBy(u => TextOf(u, sort.By), StringComparer.OrdinalIgnoreCase)
            : users.OrderByDescending(u => TextOf(u, sort.By), StringComparer.OrdinalIgnoreCase);

        return ordered.ThenBy(u => u.Id);
    }

    private static string TextOf(User user, UserSortBy by) => by switch
    {
        UserSortBy.Username => user.Username,
        _ => throw new ArgumentOutOfRangeException(nameof(by), by, null),
    };
}
