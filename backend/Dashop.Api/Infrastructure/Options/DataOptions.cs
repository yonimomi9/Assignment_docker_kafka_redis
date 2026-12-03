namespace Dashop.Api.Infrastructure.Options;

/// <summary>Settings for where the JSON data files live.</summary>
public sealed class DataOptions
{
    public const string SectionName = "Data";

    /// <summary>Folder for the JSON files. Relative paths start at the content root.</summary>
    public string Path { get; set; } = "Data";
}
