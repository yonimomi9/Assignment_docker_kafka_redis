using Dashop.Api.Infrastructure;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;

namespace Dashop.Api.Repositories;

public sealed class JsonUserRepository : IUserRepository
{
    private readonly JsonFileStore<User> _store;

    public JsonUserRepository(JsonFileStore<User> store)
    {
        _store = store;
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var users = await _store.ReadAllAsync(ct);
        return users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default) =>
        await _store.ReadAllAsync(ct);
}
