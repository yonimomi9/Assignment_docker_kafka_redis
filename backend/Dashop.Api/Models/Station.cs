namespace Dashop.Api.Models;

/// <summary>
/// A device (endpoint) on the network. Stored in the MySQL table "stations".
/// Field names follow the column headers of the Figma table.
/// "Faculty" keeps the name from the design and means the block reason.
/// </summary>
public sealed class Station
{
    public Station(
        int id,
        string mac,
        string ip,
        string switchDetails,
        string operatingSystem,
        string faculty,
        string blockType,
        StationStatus status,
        DateTimeOffset? releasedUntil)
    {
        Id = id;
        Mac = mac;
        Ip = ip;
        SwitchDetails = switchDetails;
        OperatingSystem = operatingSystem;
        Faculty = faculty;
        BlockType = blockType;
        Status = status;
        ReleasedUntil = releasedUntil;
    }

    /// <summary>The release durations the design offers: "10 Hours" and "1 hour".</summary>
    public static IReadOnlyList<int> AllowedReleaseHours { get; } = [1, 10];

    public int Id { get; private set; }
    public string Mac { get; private set; }
    public string Ip { get; private set; }
    public string SwitchDetails { get; private set; }
    public string OperatingSystem { get; private set; }
    public string Faculty { get; private set; }
    public string BlockType { get; private set; }
    public StationStatus Status { get; private set; }
    public DateTimeOffset? ReleasedUntil { get; private set; }

    /// <summary>A new station. It starts Blocked; the database gives the id.</summary>
    public static Station CreateNew(string mac, string ip, string switchDetails, string operatingSystem,
        string faculty, string blockType)
    {
        var station = new Station(0, "", "", "", "", "", "", StationStatus.Blocked, null);
        station.UpdateDetails(mac, ip, switchDetails, operatingSystem, faculty, blockType);
        return station;
    }

    /// <summary>Changes what an admin may edit. Status and release time stay.</summary>
    public void UpdateDetails(string mac, string ip, string switchDetails, string operatingSystem,
        string faculty, string blockType)
    {
        Mac = mac.Trim().ToLowerInvariant();
        Ip = ip.Trim();
        SwitchDetails = switchDetails.Trim();
        OperatingSystem = operatingSystem.Trim();
        Faculty = faculty.Trim();
        BlockType = blockType.Trim();
    }

    /// <summary>Puts the station back to Blocked and clears the release time.</summary>
    public void Block()
    {
        Status = StationStatus.Blocked;
        ReleasedUntil = null;
    }

    /// <summary>Releases the station for the given number of hours, starting at <paramref name="now"/>. Renews if already released.</summary>
    public void Release(int hours, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hours);

        Status = StationStatus.Released;
        ReleasedUntil = now.AddHours(hours).ToStoredPrecision();
    }

    /// <summary>
    /// Search rule: true when the term is empty, or appears (ignoring upper/lower case) in Mac, IP,
    /// switch details, operating system, faculty or block type.
    /// </summary>
    public bool Matches(string? term)
    {
        var text = term?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        return Contains(Mac, text)
            || Contains(Ip, text)
            || Contains(SwitchDetails, text)
            || Contains(OperatingSystem, text)
            || Contains(Faculty, text)
            || Contains(BlockType, text);
    }

    private static bool Contains(string value, string text) =>
        value.Contains(text, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the station is Released and its release time has passed.</summary>
    public bool IsReleaseExpired(DateTimeOffset now) =>
        Status == StationStatus.Released && ReleasedUntil is { } until && until <= now;
}
