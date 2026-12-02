using Dashop.Api.Dtos;

namespace Dashop.Api.Tests;

public class StationSortOptionsTests
{
    [Theory]
    [InlineData("mac", StationSortBy.Mac)]
    [InlineData("ip", StationSortBy.Ip)]
    [InlineData("switchDetails", StationSortBy.SwitchDetails)]
    [InlineData("operatingSystem", StationSortBy.OperatingSystem)]
    [InlineData("faculty", StationSortBy.Faculty)]
    [InlineData("blockType", StationSortBy.BlockType)]
    [InlineData("BLOCKTYPE", StationSortBy.BlockType)]
    [InlineData(" ip ", StationSortBy.Ip)]
    public void Every_whitelisted_column_is_accepted_in_any_case(string sortBy, StationSortBy expected)
    {
        Assert.True(StationSortOptions.TryParse(sortBy, null, out var options, out var error));
        Assert.Equal(expected, options.By);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("status")]
    [InlineData("id")]
    [InlineData("0")]
    [InlineData("99")]
    [InlineData("mac,ip")]
    public void Anything_else_is_rejected(string sortBy)
    {
        Assert.False(StationSortOptions.TryParse(sortBy, null, out _, out var error));
        Assert.Contains("sortBy", error);
    }

    [Theory]
    [InlineData("asc", SortDirection.Asc)]
    [InlineData("DESC", SortDirection.Desc)]
    [InlineData(null, SortDirection.Asc)]
    [InlineData("", SortDirection.Asc)]
    public void Direction_is_asc_or_desc_and_defaults_to_asc(string? sortDir, SortDirection expected)
    {
        Assert.True(StationSortOptions.TryParse("ip", sortDir, out var options, out _));
        Assert.Equal(expected, options.Direction);
    }

    [Fact]
    public void A_wrong_direction_is_rejected()
    {
        Assert.False(StationSortOptions.TryParse("ip", "up", out _, out var error));
        Assert.Contains("sortDir", error);
    }

    [Fact]
    public void Nothing_given_means_mac_ascending()
    {
        Assert.True(StationSortOptions.TryParse(null, null, out var options, out _));
        Assert.Equal(new StationSortOptions(StationSortBy.Mac, SortDirection.Asc), options);
    }
}
