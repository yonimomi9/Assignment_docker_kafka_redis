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

    public async Task UpdateAsync(IEnumerable<Station> changed, CancellationToken ct = default)
    {
        var byId = changed.ToDictionary(s => s.Id);

        // The store holds the lock while it reads, applies this change and writes the file.
        await _store.UpdateAsync(
            items =>
            {
                for (var i = 0; i < items.Count; i++)
                {
                    if (byId.TryGetValue(items[i].Id, out var replacement))
                    {
                        items[i] = replacement;
                    }
                }
            },
            ct);
    }
}
