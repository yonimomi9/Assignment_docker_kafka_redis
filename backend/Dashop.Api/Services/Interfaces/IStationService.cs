using Dashop.Api.Dtos;
using Dashop.Api.Models;

namespace Dashop.Api.Services.Interfaces;

public interface IStationService
{
    /// <summary>
    /// All stations, or only those with the given status and matching the search text, sorted
    /// (Mac ascending when <paramref name="sort"/> is null). Expired releases are put back to Blocked first.
    /// </summary>
    Task<IReadOnlyList<StationDto>> GetStationsAsync(
        StationStatus? status,
        string? search = null,
        StationSortOptions? sort = null,
        CancellationToken ct = default);

    /// <summary>
    /// Releases the given stations for the given hours. Only Blocked stations are released (a Released station
    /// whose time already ran out counts as Blocked). Others and unknown ids are skipped, not an error.
    /// </summary>
    Task<ReleaseStationsResponse> ReleaseAsync(ReleaseStationsRequest request, CancellationToken ct = default);
}
