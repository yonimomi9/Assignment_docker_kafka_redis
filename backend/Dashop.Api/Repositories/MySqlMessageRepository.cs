using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Repositories;

/// <summary>Board messages in MySQL.</summary>
public sealed class MySqlMessageRepository : IMessageRepository
{
    private readonly IDbContextFactory<DashopDbContext> _contexts;

    public MySqlMessageRepository(IDbContextFactory<DashopDbContext> contexts)
    {
        _contexts = contexts;
    }

    public async Task<Message> AddAsync(Message message, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        // Keep only the newest ones (by time, then id).
        var extra = await NewestFirst(db).Skip(MessageLimits.MaxStored).Select(m => m.Id).ToListAsync(ct);
        if (extra.Count > 0)
        {
            await db.Messages.Where(m => extra.Contains(m.Id)).ExecuteDeleteAsync(ct);
        }

        return message;
    }

    public async Task<IReadOnlyList<Message>> GetLatestAsync(int limit, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await NewestFirst(db).AsNoTracking().Take(limit).ToListAsync(ct);
    }

    public async Task<Message?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Messages.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    public async Task<bool> UpdateAsync(Message message, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        var stored = await db.Messages.FindAsync([message.Id], ct);
        if (stored is null)
        {
            return false;
        }

        db.Entry(stored).CurrentValues.SetValues(message);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Messages.Where(m => m.Id == id).ExecuteDeleteAsync(ct) > 0;
    }

    private static IQueryable<Message> NewestFirst(DashopDbContext db) =>
        db.Messages.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id);
}
