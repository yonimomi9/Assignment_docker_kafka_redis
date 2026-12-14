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

    /// <summary>
    /// A release means "exactly this long from now". Every existing station is released until now + hours:
    /// a Blocked station becomes Released, and a station that is already Released (running or run out) gets a new
    /// end time, which can be later or earlier than the old one. Only unknown ids are skipped.
    /// </summary>
    public async Task<ReleaseStationsResponse> ReleaseAsync(ReleaseStationsRequest request, CancellationToken ct = default)
    {
        var ids = (request.Ids ?? []).Distinct().ToList();
        var byId = (await _stations.GetAllAsync(ct)).ToDictionary(s => s.Id);
        var now = _time.GetUtcNow();

        var released = new List<Station>();
        var skipped = new List<int>();

        foreach (var id in ids)
        {
            if (byId.TryGetValue(id, out var station))
            {
                // Station.Release sets the new end time whatever the station was before (Blocked or Released).
                station.Release(request.Hours, now);
                released.Add(station);
            }
            else
            {
                skipped.Add(id); // unknown id: not an error
            }
        }

        // One repository call, so the file is written once, whatever the number of stations.
        if (released.Count > 0)
        {
            await _stations.UpdateAsync(released, ct);
        }

        return new ReleaseStationsResponse(released.Count, skipped);
    }

    public async Task<StationDto> GetByIdAsync(int id, CancellationToken ct = default) =>
        StationDto.From(await FindAsync(id, ct));

    public async Task<StationDto> CreateAsync(SaveStationRequest request, CancellationToken ct = default)
    {
        await EnsureMacIsFreeAsync(request.Mac, exceptId: null, ct);

        var station = Station.CreateNew(request.Mac, request.Ip, request.SwitchDetails, request.OperatingSystem,
            request.Faculty, request.BlockType);
        return StationDto.From(await _stations.AddAsync(station, ct));
    }

    public async Task<StationDto> UpdateAsync(int id, SaveStationRequest request, CancellationToken ct = default)
    {
        var station = await FindAsync(id, ct);
        await EnsureMacIsFreeAsync(request.Mac, exceptId: id, ct);

        station.UpdateDetails(request.Mac, request.Ip, request.SwitchDetails, request.OperatingSystem,
            request.Faculty, request.BlockType);
        if (!await _stations.UpdateDetailsAsync(station, ct))
        {
            throw NotFound(id); // removed by someone else in the meantime
        }

        return StationDto.From(station);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        if (!await _stations.DeleteAsync(id, ct))
        {
            throw NotFound(id);
        }
    }

    /// <summary>One station, with the same lazy expiry as the list.</summary>
    private async Task<Station> FindAsync(int id, CancellationToken ct)
    {
        var station = await _stations.GetByIdAsync(id, ct) ?? throw NotFound(id);
        if (station.IsReleaseExpired(_time.GetUtcNow()))
        {
            station.Block();
            await _stations.UpdateAsync([station], ct);
        }

        return station;
    }

    private async Task EnsureMacIsFreeAsync(string mac, int? exceptId, CancellationToken ct)
    {
        var wanted = mac.Trim();
        var all = await _stations.GetAllAsync(ct);
        if (all.Any(s => s.Id != exceptId && s.Mac.Equals(wanted, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException($"The MAC address \"{wanted}\" is already used by another station.");
        }
    }

    private static NotFoundException NotFound(int id) => new($"There is no station with id {id}.");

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
