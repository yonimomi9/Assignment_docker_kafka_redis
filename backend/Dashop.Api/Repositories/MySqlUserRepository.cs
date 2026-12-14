using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Repositories;

/// <summary>
/// Users in MySQL. It is a singleton and a DbContext is not thread-safe, so every method makes its own.
/// </summary>
public sealed class MySqlUserRepository : IUserRepository
{
    private const string Duplicate = "The username or email is already used by another user.";

    private readonly IDbContextFactory<DashopDbContext> _contexts;

    public MySqlUserRepository(IDbContextFactory<DashopDbContext> contexts)
    {
        _contexts = contexts;
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Users.AsNoTracking().ToListAsync(ct);
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<User> AddAsync(User user, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        db.Users.Add(user);
        await db.SaveUniqueAsync(Duplicate, ct); // EF writes the new id back into the user
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        var stored = await db.Users.FindAsync([user.Id], ct);
        if (stored is null)
        {
            return;
        }

        // Copy the new values over the loaded row: EF then updates only the columns that differ.
        db.Entry(stored).CurrentValues.SetValues(user);
        await db.SaveUniqueAsync(Duplicate, ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Users.Where(u => u.Id == id).ExecuteDeleteAsync(ct) > 0;
    }
}
