using Dashop.Api.Infrastructure;
using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;

namespace Dashop.Api.Repositories;

public sealed class JsonMessageRepository : IMessageRepository
{
    private readonly JsonFileStore<Message> _store;

    public JsonMessageRepository(JsonFileStore<Message> store)
    {
        _store = store;
    }

    public async Task<Message> AddAsync(Func<int, Message> create, CancellationToken ct = default)
    {
        Message? added = null;
        await _store.UpdateAsync(
            messages =>
            {
                var nextId = messages.Count == 0 ? 1 : messages.Max(m => m.Id) + 1;
                added = create(nextId);
                messages.Add(added);

                // Keep only the newest ones (by time, then id).
                var extra = messages.Count - JsonMessageRepositoryLimits.MaxStored;
                if (extra > 0)
                {
                    var oldest = messages.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).Take(extra).ToHashSet();
                    messages.RemoveAll(oldest.Contains);
                }
            },
            ct);
        return added!;
    }

    public async Task<IReadOnlyList<Message>> GetLatestAsync(int limit, CancellationToken ct = default) =>
        (await _store.ReadAllAsync(ct))
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(limit)
            .ToList();
}
