using System.ComponentModel.DataAnnotations;

namespace Dashop.Api.Dtos;

/// <summary>
/// Body of POST /api/stations and PUT /api/stations/{id}. Status and release time are not here on purpose:
/// only release and expiry change them (extra fields in the JSON are ignored).
/// </summary>
public sealed class SaveStationRequest
{
    [Required(ErrorMessage = "mac is required.")]
    [RegularExpression(@"^\s*[0-9A-Fa-f]{12}\s*$", ErrorMessage = "mac must be 12 hex digits, without separators.")]
    public string Mac { get; init; } = string.Empty;

    [Required(ErrorMessage = "ip is required.")]
    [StringLength(45, ErrorMessage = "ip can have at most 45 characters.")]
    [IpAddress(ErrorMessage = "ip is not a valid IP address.")]
    public string Ip { get; init; } = string.Empty;

    [Required(ErrorMessage = "switchDetails is required.")]
    [StringLength(100, ErrorMessage = "switchDetails can have at most 100 characters.")]
    public string SwitchDetails { get; init; } = string.Empty;

    [Required(ErrorMessage = "operatingSystem is required.")]
    [StringLength(50, ErrorMessage = "operatingSystem can have at most 50 characters.")]
    public string OperatingSystem { get; init; } = string.Empty;

    [Required(ErrorMessage = "faculty is required.")]
    [StringLength(50, ErrorMessage = "faculty can have at most 50 characters.")]
    public string Faculty { get; init; } = string.Empty;

    [Required(ErrorMessage = "blockType is required.")]
    [StringLength(50, ErrorMessage = "blockType can have at most 50 characters.")]
    public string BlockType { get; init; } = string.Empty;
}
