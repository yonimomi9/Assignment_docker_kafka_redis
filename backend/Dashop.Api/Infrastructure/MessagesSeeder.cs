using Dashop.Api.Models;

namespace Dashop.Api.Infrastructure;

/// <summary>Creates messages.json with a few sample messages on first run. Does nothing if the file exists.</summary>
public sealed class MessagesSeeder
{
    private readonly JsonFileStore<Message> _store;
    private readonly TimeProvider _time;

    public MessagesSeeder(JsonFileStore<Message> store, TimeProvider time)
    {
        _store = store;
        _time = time;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (_store.Exists())
        {
            return;
        }

        // Only the 3 real types, a few minutes apart so the board shows different times.
        var now = _time.GetUtcNow();
        var messages = new List<Message>
        {
            new(1, MessageType.User, "User dana was added", now.AddMinutes(-50)),
            new(2, MessageType.StationReleased, "2 stations released", now.AddMinutes(-35)),
            new(3, MessageType.StationsBlocked, "1 station blocked again (release ended)", now.AddMinutes(-20)),
            new(4, MessageType.StationReleased, "1 station released", now.AddMinutes(-5)),
        };

        await _store.WriteAllAsync(messages, ct);
    }
}
