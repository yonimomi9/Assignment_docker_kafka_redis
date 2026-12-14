using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Infrastructure;

/// <summary>Fills an empty messages table with the 8 sample messages from the design. Does nothing when the table has rows.</summary>
public sealed class MessagesSeeder
{
    private readonly IDbContextFactory<DashopDbContext> _contexts;
    private readonly TimeProvider _time;

    public MessagesSeeder(IDbContextFactory<DashopDbContext> contexts, TimeProvider time)
    {
        _contexts = contexts;
        _time = time;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        if (await db.Messages.AnyAsync(ct))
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

        db.Messages.AddRange(messages);
        await db.SaveChangesAsync(ct);
    }
}
