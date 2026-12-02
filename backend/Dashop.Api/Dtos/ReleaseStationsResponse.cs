namespace Dashop.Api.Dtos;

/// <summary>Result of a release: how many stations were released, and which ids were skipped.</summary>
public sealed record ReleaseStationsResponse(int ReleasedCount, IReadOnlyList<int> SkippedIds);
