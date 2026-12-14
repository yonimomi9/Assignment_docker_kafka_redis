using Dashop.Api.Dtos;

namespace Dashop.Api.Services.Interfaces;

public interface IUserService
{
    /// <summary>
    /// One page of users that match the search, sorted (ties by id). TotalCount counts every match, on all pages.
    /// A page after the last one gives an empty list with the correct total.
    /// </summary>
    Task<PagedResult<UserDto>> GetUsersAsync(UserListQuery query, CancellationToken ct = default);

    /// <summary>One user. Unknown id: NotFoundException.</summary>
    Task<UserDto> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Creates a user with the initial password from configuration. Duplicate username or email: ConflictException.</summary>
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates a user. Unknown id: NotFoundException. Duplicate username or email (other users): ConflictException.
    /// Taking the Admin role from the last Admin: ConflictException.
    /// </summary>
    Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default);

    /// <summary>
    /// Removes a user. Unknown id: NotFoundException. Removing yourself or the last Admin: ConflictException.
    /// </summary>
    Task DeleteAsync(int id, int currentUserId, CancellationToken ct = default);
}
