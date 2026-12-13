namespace Dashop.Api.Models;

public static class Timestamps
{
    /// <summary>
    /// MySQL datetime(6) keeps microseconds, .NET keeps one digit more. Cutting that digit when a time is made
    /// means the database gives back exactly the same instant.
    /// </summary>
    public static DateTimeOffset ToStoredPrecision(this DateTimeOffset value) =>
        value.AddTicks(-(value.Ticks % TimeSpan.TicksPerMicrosecond));
}
