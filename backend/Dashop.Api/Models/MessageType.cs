namespace Dashop.Api.Models;

/// <summary>
/// The board message types, stored in MySQL as the word. The API stores sample messages
/// and those an admin writes; no feature writes them by itself.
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
