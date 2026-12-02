namespace Dashop.Api.Dtos;

/// <summary>The columns the stations list can be sorted by. This is the whitelist for ?sortBy=.</summary>
public enum StationSortBy
{
    Mac,
    Ip,
    SwitchDetails,
    OperatingSystem,
    Faculty,
    BlockType,
}

public enum SortDirection
{
    Asc,
    Desc,
}

/// <summary>A typed sort choice, so the layers below the controller never pass raw strings around.</summary>
public sealed record StationSortOptions(StationSortBy By, SortDirection Direction)
{
    /// <summary>What the list uses when nothing is sent: Mac ascending (the sorted column in the design).</summary>
    public static StationSortOptions Default { get; } = new(StationSortBy.Mac, SortDirection.Asc);

    /// <summary>
    /// Reads ?sortBy= and ?sortDir=. Missing or blank values mean the default.
    /// Only the exact column names (any upper/lower case) and "asc"/"desc" are accepted: no numbers, no other text.
    /// </summary>
    public static bool TryParse(string? sortBy, string? sortDir, out StationSortOptions options, out string? error)
    {
        options = Default;
        error = null;

        var by = Default.By;
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            var column = Enum.GetValues<StationSortBy>()
                .Cast<StationSortBy?>()
                .FirstOrDefault(v => string.Equals(v.ToString(), sortBy.Trim(), StringComparison.OrdinalIgnoreCase));
            if (column is null)
            {
                error = $"sortBy must be one of: {string.Join(", ", Enum.GetNames<StationSortBy>().Select(ToCamelCase))}.";
                return false;
            }

            by = column.Value;
        }

        var direction = Default.Direction;
        if (!string.IsNullOrWhiteSpace(sortDir))
        {
            var text = sortDir.Trim();
            if (string.Equals(text, "asc", StringComparison.OrdinalIgnoreCase))
            {
                direction = SortDirection.Asc;
            }
            else if (string.Equals(text, "desc", StringComparison.OrdinalIgnoreCase))
            {
                direction = SortDirection.Desc;
            }
            else
            {
                error = "sortDir must be asc or desc.";
                return false;
            }
        }

        options = new StationSortOptions(by, direction);
        return true;
    }

    private static string ToCamelCase(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
