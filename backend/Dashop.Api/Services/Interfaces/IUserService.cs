using Dashop.Api.Dtos;

namespace Dashop.Api.Services.Interfaces;

public interface IUserService
{
    /// <summary>
    /// One page of users that match the search, sorted (ties by id). TotalCount counts every match, on all pages.
    /// A page after the last one gives an empty list with the correct total.
    /// </summary>
    Task<PagedResult<UserDto>> GetUsersAsync(UserListQuery query, CancellationToken ct = default);
}
