namespace Dashop.Api.Infrastructure.Options;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    /// <summary>Password given to every seeded user (sample data only).</summary>
    public string InitialPassword { get; set; } = string.Empty;
}
