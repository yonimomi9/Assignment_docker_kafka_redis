using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);

    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default);

    Task<User?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>
    /// Adds a user. The new id (highest id + 1) is chosen while the file is locked, so two requests never get the
    /// same id. <paramref name="create"/> builds the user from that id.
    /// </summary>
    Task<User> AddAsync(Func<int, User> create, CancellationToken ct = default);

    /// <summary>Saves a changed user (matched by id).</summary>
    Task UpdateAsync(User user, CancellationToken ct = default);

    /// <summary>Removes the user. False when there was no user with that id.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
