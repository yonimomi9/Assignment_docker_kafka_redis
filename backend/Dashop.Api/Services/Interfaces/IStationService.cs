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
    /// Releases the given stations for the given hours. A release means "exactly this long from now":
    /// every existing station gets the end time now + hours. That also renews a station that is already Released,
    /// and the new end time replaces the old one even if it is earlier. Only unknown ids are skipped (not an error).
    /// </summary>
    Task<ReleaseStationsResponse> ReleaseAsync(ReleaseStationsRequest request, CancellationToken ct = default);

    /// <summary>One station, with an expired release already put back to Blocked. Unknown id: NotFoundException.</summary>
    Task<StationDto> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Creates a Blocked station. A MAC that is already used: ConflictException.</summary>
    Task<StationDto> CreateAsync(SaveStationRequest request, CancellationToken ct = default);

    /// <summary>Changes the details, not status or release time. NotFoundException, or ConflictException for a used MAC.</summary>
    Task<StationDto> UpdateAsync(int id, SaveStationRequest request, CancellationToken ct = default);

    /// <summary>Removes a station. Unknown id: NotFoundException.</summary>
    Task DeleteAsync(int id, CancellationToken ct = default);
}
