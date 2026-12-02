using Dashop.Api.Services;

namespace Dashop.Api.Tests;

public class IpAddressComparerTests
{
    private static string[] Sorted(params string[] ips) => [.. ips.Order(IpAddressComparer.Instance)];

    [Fact]
    public void Numbers_are_compared_as_numbers_not_as_text()
    {
        Assert.Equal(
            ["10.20.0.2", "10.20.0.11", "10.20.1.1", "10.100.0.1"],
            Sorted("10.20.0.11", "10.100.0.1", "10.20.1.1", "10.20.0.2"));
    }

    [Fact]
    public void Text_order_would_get_it_wrong_which_is_why_the_comparer_exists()
    {
        Assert.True(string.CompareOrdinal("10.20.0.11", "10.20.0.2") < 0);
        Assert.True(IpAddressComparer.Instance.Compare("10.20.0.11", "10.20.0.2") > 0);
    }

    [Fact]
    public void Same_address_is_equal()
    {
        Assert.Equal(0, IpAddressComparer.Instance.Compare("10.0.0.1", "10.0.0.1"));
    }

    [Fact]
    public void Invalid_text_goes_after_valid_addresses_and_does_not_throw()
    {
        Assert.Equal(
            ["10.0.0.1", "10.0.0.2", "123.456.7.890", "abc"],
            Sorted("abc", "10.0.0.2", "123.456.7.890", "10.0.0.1"));
    }

    [Fact]
    public void Empty_and_null_are_handled()
    {
        Assert.Equal(["10.0.0.1", "", ], Sorted("", "10.0.0.1"));
        Assert.True(IpAddressComparer.Instance.Compare(null, "10.0.0.1") > 0);
        Assert.Equal(0, IpAddressComparer.Instance.Compare(null, null));
    }

    [Fact]
    public void Ipv4_comes_before_ipv6()
    {
        Assert.True(IpAddressComparer.Instance.Compare("255.255.255.255", "::1") < 0);
    }
}
