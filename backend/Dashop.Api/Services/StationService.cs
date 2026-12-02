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

    public async Task<IReadOnlyList<StationDto>> GetStationsAsync(
        StationStatus? status,
        string? search = null,
        StationSortOptions? sort = null,
        CancellationToken ct = default)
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

        var matching = all
            .Where(s => status is null || s.Status == status)
            .Where(s => s.Matches(search));

        return Sort(matching, sort ?? StationSortOptions.Default)
            .Select(StationDto.From)
            .ToList();
    }

    public async Task<ReleaseStationsResponse> ReleaseAsync(ReleaseStationsRequest request, CancellationToken ct = default)
    {
        var ids = (request.Ids ?? []).Distinct().ToList();
        var byId = (await _stations.GetAllAsync(ct)).ToDictionary(s => s.Id);
        var now = _time.GetUtcNow();

        var released = new List<Station>();
        var skipped = new List<int>();

        foreach (var id in ids)
        {
            // Unknown id, or a station that is still released: skip it.
            // A release that has already run out is the same as Blocked (expiry is lazy), so it can be released again.
            if (byId.TryGetValue(id, out var station) && (station.Status == StationStatus.Blocked || station.IsReleaseExpired(now)))
            {
                station.Release(request.Hours, now);
                released.Add(station);
            }
            else
            {
                skipped.Add(id);
            }
        }

        // One repository call, so the file is written once, whatever the number of stations.
        if (released.Count > 0)
        {
            await _stations.UpdateAsync(released, ct);
        }

        return new ReleaseStationsResponse(released.Count, skipped);
    }

    /// <summary>Sorts after filtering. Equal values keep a steady order by id. IP is compared by its numbers.</summary>
    private static IEnumerable<Station> Sort(IEnumerable<Station> stations, StationSortOptions sort)
    {
        var ordered = (sort.By, sort.Direction) switch
        {
            (StationSortBy.Ip, SortDirection.Asc) => stations.OrderBy(s => s.Ip, IpAddressComparer.Instance),
            (StationSortBy.Ip, SortDirection.Desc) => stations.OrderByDescending(s => s.Ip, IpAddressComparer.Instance),
            (_, SortDirection.Asc) => stations.OrderBy(s => TextOf(s, sort.By), StringComparer.OrdinalIgnoreCase),
            _ => stations.OrderByDescending(s => TextOf(s, sort.By), StringComparer.OrdinalIgnoreCase),
        };

        return ordered.ThenBy(s => s.Id);
    }

    private static string TextOf(Station station, StationSortBy by) => by switch
    {
        StationSortBy.Mac => station.Mac,
        StationSortBy.SwitchDetails => station.SwitchDetails,
        StationSortBy.OperatingSystem => station.OperatingSystem,
        StationSortBy.Faculty => station.Faculty,
        StationSortBy.BlockType => station.BlockType,
        _ => throw new ArgumentOutOfRangeException(nameof(by), by, null),
    };
}
