using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);

    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);

    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Adds a user. The database chooses the id and it is set on the returned user.</summary>
    Task<User> AddAsync(User user, CancellationToken ct = default);

    /// <summary>Saves a changed user (matched by id).</summary>
    Task UpdateAsync(User user, CancellationToken ct = default);

    /// <summary>Removes the user. False when there was no user with that id.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
