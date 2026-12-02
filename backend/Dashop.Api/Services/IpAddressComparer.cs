using System.Net;

namespace Dashop.Api.Services;

/// <summary>
/// Compares IP addresses by their numbers, not by their letters: 10.20.0.2 comes before 10.20.0.11.
/// It is a small class with no dependencies, so it can be tested alone.
/// Text that is not a valid IP address is placed after the valid ones and compared as plain text.
/// </summary>
public sealed class IpAddressComparer : IComparer<string?>
{
    public static IpAddressComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        var a = Parse(x);
        var b = Parse(y);

        if (a is null && b is null)
        {
            return StringComparer.OrdinalIgnoreCase.Compare(x, y);
        }

        if (a is null)
        {
            return 1;
        }

        if (b is null)
        {
            return -1;
        }

        var left = a.GetAddressBytes();
        var right = b.GetAddressBytes();

        // IPv4 (4 bytes) before IPv6 (16 bytes), then byte by byte.
        if (left.Length != right.Length)
        {
            return left.Length.CompareTo(right.Length);
        }

        for (var i = 0; i < left.Length; i++)
        {
            var result = left[i].CompareTo(right[i]);
            if (result != 0)
            {
                return result;
            }
        }

        return 0;
    }

    private static IPAddress? Parse(string? text) =>
        IPAddress.TryParse(text?.Trim(), out var address) ? address : null;
}
