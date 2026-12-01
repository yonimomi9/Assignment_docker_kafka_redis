using Dashop.Api.Models;

namespace Dashop.Api.Repositories.Interfaces;

public interface IStationRepository
{
    Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default);
}
