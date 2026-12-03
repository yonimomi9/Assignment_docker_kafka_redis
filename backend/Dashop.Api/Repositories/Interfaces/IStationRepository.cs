using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IStationRepository
{
    Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves the given stations (matched by id). Other stations are left as they are.</summary>
    Task UpdateAsync(IEnumerable<Station> changed, CancellationToken ct = default);
}
