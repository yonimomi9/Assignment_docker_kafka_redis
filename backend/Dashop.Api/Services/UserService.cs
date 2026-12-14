using Dashop.Api.Dtos;
using Dashop.Api.Infrastructure;
using Dashop.Api.Infrastructure.Options;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace Dashop.Api.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly SeedOptions _seed;

    public UserService(IUserRepository users, IPasswordHasher hasher, IOptions<SeedOptions> seed)
    {
        _users = users;
        _hasher = hasher;
        _seed = seed.Value;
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

    public async Task<UserDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        UserDto.From(await _users.GetByIdAsync(id, ct) ?? throw new NotFoundException($"There is no user with id {id}."));

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        EnsureUnique(await _users.GetAllAsync(ct), request.Username, request.Email, exceptId: null);

        // The password itself is never returned.
        var hash = _hasher.Hash(_seed.InitialPassword);
        var roles = request.Roles is { Count: > 0 } ? request.Roles.Distinct() : [Roles.Operator];

        var user = await _users.AddAsync(
            User.CreateNew(request.Username, request.FirstName, request.LastName, request.Email, hash, roles),
            ct);
        return UserDto.From(user);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default)
    {
        var all = await _users.GetAllAsync(ct);
        var user = all.FirstOrDefault(u => u.Id == id) ?? throw new NotFoundException($"There is no user with id {id}.");

        EnsureUnique(all, request.Username, request.Email, exceptId: id);

        var losesAdmin = user.IsAdmin && request.Roles is not null && !request.Roles.Contains(Roles.Admin);
        if (losesAdmin && all.Count(u => u.IsAdmin) == 1)
        {
            throw new ConflictException("This is the last Admin. Give another user the Admin role first.");
        }

        user.UpdateDetails(request.Username, request.FirstName, request.LastName, request.Email, request.Roles?.Distinct());
        await _users.UpdateAsync(user, ct);
        return UserDto.From(user);
    }

    public async Task DeleteAsync(int id, int currentUserId, CancellationToken ct = default)
    {
        var all = await _users.GetAllAsync(ct);
        var user = all.FirstOrDefault(u => u.Id == id) ?? throw new NotFoundException($"There is no user with id {id}.");

        if (id == currentUserId)
        {
            throw new ConflictException("You cannot remove yourself.");
        }

        if (user.IsAdmin && all.Count(u => u.IsAdmin) == 1)
        {
            throw new ConflictException("This is the last Admin and cannot be removed.");
        }

        await _users.DeleteAsync(id, ct);
    }

    /// <summary>Username and email are unique, ignoring upper/lower case. <paramref name="exceptId"/> is the user being edited.</summary>
    private static void EnsureUnique(IEnumerable<User> users, string username, string email, int? exceptId)
    {
        var others = users.Where(u => u.Id != exceptId).ToList();
        if (others.Any(u => u.HasUsername(username)))
        {
            throw new ConflictException($"The username \"{username.Trim()}\" is already taken.");
        }

        if (others.Any(u => u.HasEmail(email)))
        {
            throw new ConflictException($"The email \"{email.Trim()}\" is already used by another user.");
        }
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
