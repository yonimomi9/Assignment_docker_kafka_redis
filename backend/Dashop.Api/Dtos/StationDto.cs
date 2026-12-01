using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>What the API shows about a station. Same field names as the client model.</summary>
public sealed record StationDto(
    int Id,
    string Mac,
    string Ip,
    string SwitchDetails,
    string OperatingSystem,
    string Faculty,
    string BlockType,
    StationStatus Status,
    DateTimeOffset? ReleasedUntil)
{
    public static StationDto From(Station station) =>
        new(
            station.Id,
            station.Mac,
            station.Ip,
            station.SwitchDetails,
            station.OperatingSystem,
            station.Faculty,
            station.BlockType,
            station.Status,
            station.ReleasedUntil);
}
