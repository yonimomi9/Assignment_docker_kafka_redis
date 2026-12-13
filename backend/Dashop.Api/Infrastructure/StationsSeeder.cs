using Dashop.Api.Infrastructure.Database;
using Dashop.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Dashop.Api.Infrastructure;

/// <summary>Fills an empty stations table with sample stations. Does nothing when the table has rows.</summary>
public sealed class StationsSeeder
{
    private const string NoInfo = "מידע לא זמין"; // Hebrew: "information not available", as in the design

    private static readonly string[] OperatingSystems =
        ["Windows machine", "CounterACT Device", "Linux machine", "Apple device", "Android device"];

    // Reason (the "Faculty" column) and block type go together in the design.
    private static readonly (string Reason, string BlockType)[] Reasons =
    [
        ("New Device", "acl"),
        ("Fingerprint Failure", "Port Block"),
        ("Dot1X Auth Failed", "Port Block"),
        ("New Device", "acl"),
    ];

    private readonly IDbContextFactory<DashopDbContext> _contexts;
    private readonly TimeProvider _time;

    public StationsSeeder(IDbContextFactory<DashopDbContext> contexts, TimeProvider time)
    {
        _contexts = contexts;
        _time = time;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await using var db = await _contexts.CreateDbContextAsync(ct);
        if (await db.Stations.AnyAsync(ct))
        {
            return;
        }

        var now = _time.GetUtcNow();
        var stations = new List<Station>();

        for (var i = 1; i <= 25; i++)
        {
            var (reason, blockType) = Reasons[i % Reasons.Length];
            var mac = $"{0x123c456d7800 + i * 0x1111:x12}";
            var ip = $"10.20.{i / 10}.{10 + i}";
            var switchDetails = i % 5 == 1 ? NoInfo : $"Gi/1/0/{i}:12.3.4.{500 + i}";
            var os = OperatingSystems[i % OperatingSystems.Length];

            var station = new Station(i, mac, ip, switchDetails, os, reason, blockType, StationStatus.Blocked, null);

            // Stations 4 to 7 are released for a few hours. 8 and 9 were released and the time has already passed
            // (they stay "Released" in the table until the expiry step puts them back to Blocked).
            if (i is >= 4 and <= 7)
            {
                station.Release(hours: i % 2 == 0 ? 1 : 10, now);
            }
            else if (i is 8 or 9)
            {
                station.Release(hours: 1, now.AddHours(-3));
            }

            stations.Add(station);
        }

        db.Stations.AddRange(stations);
        await db.SaveChangesAsync(ct);
    }
}
