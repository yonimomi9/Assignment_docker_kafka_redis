using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IStationRepository
{
    Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default);

    Task<Station?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Adds a station. The database chooses the id and it is set on the returned station.</summary>
    Task<Station> AddAsync(Station station, CancellationToken ct = default);

    /// <summary>Saves status and release time of the given stations (matched by id), and nothing else.</summary>
    Task UpdateAsync(IEnumerable<Station> changed, CancellationToken ct = default);

    /// <summary>Saves the editable details, never status or release time. False when there is no such station.</summary>
    Task<bool> UpdateDetailsAsync(Station station, CancellationToken ct = default);

    /// <summary>Removes the station. False when there was no station with that id.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
