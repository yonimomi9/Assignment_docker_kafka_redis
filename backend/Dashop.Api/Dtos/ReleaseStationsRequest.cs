using System.ComponentModel.DataAnnotations;
using Dashop.Api.Models;

namespace Dashop.Api.Dtos;

/// <summary>Body of POST /api/stations/release: which stations, and for how many hours.</summary>
public sealed class ReleaseStationsRequest : IValidatableObject
{
    public const int MaxIds = 500;

    [Required(ErrorMessage = "ids is required.")]
    [MinLength(1, ErrorMessage = "ids must have at least one id.")]
    [MaxLength(MaxIds, ErrorMessage = "ids can have at most 500 ids.")]
    public List<int>? Ids { get; init; }

    public int Hours { get; init; }

    /// <summary>Only the durations of the design (10 Hours and 1 hour) are allowed. The rule itself lives in Station.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Station.AllowedReleaseHours.Contains(Hours))
        {
            yield return new ValidationResult(
                $"hours must be one of: {string.Join(", ", Station.AllowedReleaseHours)}.",
                [nameof(Hours)]);
        }
    }
}
