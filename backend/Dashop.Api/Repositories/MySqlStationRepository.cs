using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Repositories;

/// <summary>Stations in MySQL.</summary>
public sealed class MySqlStationRepository : IStationRepository
{
    private readonly IDbContextFactory<DashopDbContext> _contexts;

    public MySqlStationRepository(IDbContextFactory<DashopDbContext> contexts)
    {
        _contexts = contexts;
    }

    public async Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Stations.AsNoTracking().ToListAsync(ct);
    }

    public async Task UpdateAsync(IEnumerable<Station> changed, CancellationToken ct = default)
    {
        var byId = changed.ToDictionary(s => s.Id);
        var ids = byId.Keys.ToList();

        await using var db = await _contexts.CreateDbContextAsync(ct);
        foreach (var stored in await db.Stations.Where(s => ids.Contains(s.Id)).ToListAsync(ct))
        {
            db.Entry(stored).CurrentValues.SetValues(byId[stored.Id]);
        }

        // One save = one transaction: all the stations change, or none.
        await db.SaveChangesAsync(ct);
    }
}
