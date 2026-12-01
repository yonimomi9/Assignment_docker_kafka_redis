using Dashop.Api.Infrastructure;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;

namespace Dashop.Api.Repositories;

public sealed class JsonStationRepository : IStationRepository
{
    private readonly JsonFileStore<Station> _store;

    public JsonStationRepository(JsonFileStore<Station> store)
    {
        _store = store;
    }

    public async Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default) =>
        await _store.ReadAllAsync(ct);
}
