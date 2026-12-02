using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services.Interfaces;

namespace Dashop.Api.Services;

public sealed class StationService : IStationService
{
    private readonly IStationRepository _stations;
    private readonly TimeProvider _time;

    public StationService(IStationRepository stations, TimeProvider time)
    {
        _stations = stations;
        _time = time;
    }

    public async Task<IReadOnlyList<StationDto>> GetStationsAsync(StationStatus? status, string? search = null, CancellationToken ct = default)
    {
        var all = await _stations.GetAllAsync(ct);

        // Expiry is applied lazily, when the list is read. There is no background timer or scheduled job:
        // that keeps this project simple, and a station is correct whenever someone looks at it.
        var now = _time.GetUtcNow();
        var expired = all.Where(s => s.IsReleaseExpired(now)).ToList();
        if (expired.Count > 0)
        {
            foreach (var station in expired)
            {
                station.Block();
            }

            await _stations.UpdateAsync(expired, ct);
        }

        return all
            .Where(s => status is null || s.Status == status)
            .Where(s => s.Matches(search))
            .Select(StationDto.From)
            .ToList();
    }
}
