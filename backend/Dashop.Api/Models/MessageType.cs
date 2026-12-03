namespace Dashop.Api.Models;

/// <summary>
/// The board message types that match real events in the app. Stored in messages.json as the word.
/// The design also shows segment, error and success rows; those are placeholders with no feature (Rule 10).
/// </summary>
public enum MessageType
{
    /// <summary>Stations were released or renewed (green laptop).</summary>
    StationReleased,

    /// <summary>Expired releases were put back to Blocked (orange laptop).</summary>
    StationsBlocked,

    /// <summary>A user was added, edited or removed (blue person).</summary>
    User,
}
