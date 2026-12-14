using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Repositories;

/// <summary>Stations in MySQL.</summary>
public sealed class MySqlStationRepository : IStationRepository
{
    private const string Duplicate = "The MAC address is already used by another station.";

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
            var entry = db.Entry(stored);
            entry.Property(s => s.Status).CurrentValue = byId[stored.Id].Status;
            entry.Property(s => s.ReleasedUntil).CurrentValue = byId[stored.Id].ReleasedUntil;
        }

        // One save = one transaction: all the stations change, or none.
        await db.SaveChangesAsync(ct);
    }

    public async Task<Station?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Stations.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<Station> AddAsync(Station station, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        db.Stations.Add(station);
        await db.SaveUniqueAsync(Duplicate, ct);
        return station;
    }

    public async Task<bool> UpdateDetailsAsync(Station station, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        var stored = await db.Stations.FindAsync([station.Id], ct);
        if (stored is null)
        {
            return false;
        }

        stored.UpdateDetails(station.Mac, station.Ip, station.SwitchDetails, station.OperatingSystem,
            station.Faculty, station.BlockType);
        await db.SaveUniqueAsync(Duplicate, ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        return await db.Stations.Where(s => s.Id == id).ExecuteDeleteAsync(ct) > 0;
    }
}
