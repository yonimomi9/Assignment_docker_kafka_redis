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

    public async Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        (await _store.ReadAllAsync(ct)).FirstOrDefault(u => u.Id == id);

    public async Task<User> AddAsync(Func<int, User> create, CancellationToken ct = default)
    {
        User? added = null;
        await _store.UpdateAsync(
            users =>
            {
                var nextId = users.Count == 0 ? 1 : users.Max(u => u.Id) + 1;
                added = create(nextId);
                users.Add(added);
            },
            ct);
        return added!;
    }

    public Task UpdateAsync(User user, CancellationToken ct = default) =>
        _store.UpdateAsync(
            users =>
            {
                var index = users.FindIndex(u => u.Id == user.Id);
                if (index >= 0)
                {
                    users[index] = user;
                }
            },
            ct);

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var removed = false;
        await _store.UpdateAsync(users => removed = users.RemoveAll(u => u.Id == id) > 0, ct);
        return removed;
    }
}
