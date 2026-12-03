using Dashop.Api.Models;

namespace Dashop.Api.Infrastructure;

/// <summary>Creates messages.json with the 8 sample messages from the design on first run. Does nothing if the file exists.</summary>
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

        // Same rows and order as the design board, newest first, 15 minutes apart.
        // Ids grow with time, so the newest message has the highest id.
        (MessageType Type, string Text)[] samples =
        [
            (MessageType.Segment, "Obtained 2 segments"),
            (MessageType.Error, "Placeholder error message"),
            (MessageType.User, "User role were obtained"),
            (MessageType.Success, "Placeholder success message"),
            (MessageType.Segment, "Obtained 5 segments"),
            (MessageType.StationReleased, "1 station released"),
            (MessageType.Segment, "A new segment was added"),
            (MessageType.StationsBlocked, "12 blocked stations found"),
        ];

        var now = _time.GetUtcNow();
        var messages = samples
            .Select((s, i) => new Message(samples.Length - i, s.Type, s.Text, now.AddMinutes(-15 * i)))
            .ToList();

        await _store.WriteAllAsync(messages, ct);
    }
}
