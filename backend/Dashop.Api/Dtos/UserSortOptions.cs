namespace Dashop.Api.Dtos;

/// <summary>
/// The columns the users list can be sorted by. This is the whitelist for ?sortBy=.
/// Only Username has a sort arrow in the design (04-admin-users.png), so it is the only one.
/// </summary>
public enum UserSortBy
{
    Username,
}

/// <summary>A typed sort choice for the users list. SortDirection is shared with the stations list.</summary>
public sealed record UserSortOptions(UserSortBy By, SortDirection Direction)
{
    /// <summary>What the list uses when nothing is sent: Username ascending (as in the design).</summary>
    public static UserSortOptions Default { get; } = new(UserSortBy.Username, SortDirection.Asc);

    /// <summary>
    /// Reads ?sortBy= and ?sortDir=. Missing or blank values mean the default.
    /// Only the exact column name (any upper/lower case) and "asc"/"desc" are accepted.
    /// </summary>
    public static bool TryParse(string? sortBy, string? sortDir, out UserSortOptions options, out string? error)
    {
        options = Default;
        error = null;

        var by = Default.By;
        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            var column = Enum.GetValues<UserSortBy>()
                .Cast<UserSortBy?>()
                .FirstOrDefault(v => string.Equals(v.ToString(), sortBy.Trim(), StringComparison.OrdinalIgnoreCase));
            if (column is null)
            {
                error = $"sortBy must be one of: {string.Join(", ", Enum.GetNames<UserSortBy>().Select(ToCamelCase))}.";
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

        options = new UserSortOptions(by, direction);
        return true;
    }

    private static string ToCamelCase(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
