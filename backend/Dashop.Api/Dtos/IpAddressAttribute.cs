using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Sockets;

namespace Dashop.Api.Dtos;

/// <summary>A full IPv4 address (four numbers) or an IPv6 address. A missing value is left to [Required].</summary>
public sealed class IpAddressAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        var trimmed = text.Trim();

        // .NET also reads "5" or "010.0.0.1" as addresses. For IPv4 only the normal written form is accepted.
        return IPAddress.TryParse(trimmed, out var address)
            && (address.AddressFamily == AddressFamily.InterNetworkV6 || address.ToString() == trimmed);
    }
}
