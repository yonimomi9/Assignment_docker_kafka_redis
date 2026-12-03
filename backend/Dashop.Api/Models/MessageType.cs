namespace Dashop.Api.Models;

/// <summary>
/// The board message types, stored in messages.json as the word. All messages are seeded samples:
/// the board is read-only and no feature writes them.
/// </summary>
public enum MessageType
{
    /// <summary>Stations were released (green laptop).</summary>
    StationReleased,

    /// <summary>Blocked stations (orange laptop).</summary>
    StationsBlocked,

    /// <summary>User or role news (blue person).</summary>
    User,

    /// <summary>Segment news (blue-purple branch). Display only, no segments feature.</summary>
    Segment,

    /// <summary>An error notice (red). Display only.</summary>
    Error,

    /// <summary>A success notice (green). Display only.</summary>
    Success,
}
