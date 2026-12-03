namespace Dashop.Api.Dtos;

/// <summary>One page of a list. TotalCount is the number of matching items on all pages together.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
