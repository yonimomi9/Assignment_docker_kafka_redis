namespace Dashop.Api.Dtos;

/// <summary>
/// One request for the users list: search text, sort and page. Built only through <see cref="TryCreate"/>,
/// so the service always receives checked values and never raw query strings.
/// </summary>
public sealed record UserListQuery(string? Search, UserSortOptions Sort, int Page, int PageSize)
{
    public const int MaxSearchLength = 100;

    /// <summary>The choices of the "Show" dropdown (05-edit-user.png and 06-remove-user.png show 50 selected).</summary>
    public static IReadOnlyList<int> AllowedPageSizes { get; } = [10, 25, 50, 100];

    public const int DefaultPageSize = 50;

    /// <summary>Username ascending, page 1, 50 rows, no search.</summary>
    public static UserListQuery Default { get; } = new(null, UserSortOptions.Default, 1, DefaultPageSize);

    /// <summary>
    /// Checks the raw values. Missing values mean the defaults. The search is trimmed (blank means no search)
    /// and has at most 100 characters; the page starts at 1; the page size must be one of <see cref="AllowedPageSizes"/>.
    /// </summary>
    public static bool TryCreate(
        string? search,
        string? sortBy,
        string? sortDir,
        int? page,
        int? pageSize,
        out UserListQuery query,
        out string? error)
    {
        query = Default;

        var text = search?.Trim();
        if (text is { Length: > MaxSearchLength })
        {
            error = $"The search text can have at most {MaxSearchLength} characters.";
            return false;
        }

        if (!UserSortOptions.TryParse(sortBy, sortDir, out var sort, out error))
        {
            return false;
        }

        var pageNumber = page ?? 1;
        if (pageNumber < 1)
        {
            error = "page must be 1 or more.";
            return false;
        }

        var size = pageSize ?? DefaultPageSize;
        if (!AllowedPageSizes.Contains(size))
        {
            error = $"pageSize must be one of: {string.Join(", ", AllowedPageSizes)}.";
            return false;
        }

        query = new UserListQuery(string.IsNullOrEmpty(text) ? null : text, sort, pageNumber, size);
        return true;
    }
}
