using Dashop.Api.Models;

namespace Dashop.Api.Tests;

public class StationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Station NewStation() =>
        new(1, "123c456d7890", "10.0.0.1", "Gi/1/0/1", "Windows machine", "New Device", "acl", StationStatus.Blocked, null);

    [Fact]
    public void Release_sets_status_and_end_time()
    {
        var station = NewStation();

        station.Release(hours: 10, Now);

        Assert.Equal(StationStatus.Released, station.Status);
        Assert.Equal(Now.AddHours(10), station.ReleasedUntil);
    }

    [Fact]
    public void Release_renews_an_already_released_station()
    {
        var station = NewStation();
        station.Release(hours: 1, Now);

        station.Release(hours: 10, Now.AddMinutes(30));

        Assert.Equal(Now.AddMinutes(30).AddHours(10), station.ReleasedUntil);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Release_rejects_zero_or_negative_hours(int hours)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NewStation().Release(hours, Now));
    }

    [Fact]
    public void Block_puts_a_released_station_back_and_clears_the_time()
    {
        var station = NewStation();
        station.Release(hours: 1, Now);

        station.Block();

        Assert.Equal(StationStatus.Blocked, station.Status);
        Assert.Null(station.ReleasedUntil);
    }

    [Fact]
    public void IsReleaseExpired_is_false_while_the_release_is_running()
    {
        var station = NewStation();
        station.Release(hours: 1, Now);

        Assert.False(station.IsReleaseExpired(Now.AddMinutes(59)));
    }

    [Fact]
    public void IsReleaseExpired_is_true_once_the_time_has_passed()
    {
        var station = NewStation();
        station.Release(hours: 1, Now);

        Assert.True(station.IsReleaseExpired(Now.AddHours(1)));
        Assert.True(station.IsReleaseExpired(Now.AddHours(2)));
    }

    [Theory]
    [InlineData("456d78")]            // Mac
    [InlineData("10.0.0")]            // IP
    [InlineData("gi/1/0")]            // switch details, other case
    [InlineData("WINDOWS")]           // operating system, other case
    [InlineData("new dev")]           // faculty
    [InlineData("ACL")]               // block type
    [InlineData("  acl  ")]           // spaces around the term are ignored
    public void Matches_finds_the_term_in_any_search_field(string term)
    {
        Assert.True(NewStation().Matches(term));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Matches_everything_when_the_term_is_empty(string? term)
    {
        Assert.True(NewStation().Matches(term));
    }

    [Fact]
    public void Matches_is_false_when_no_field_contains_the_term()
    {
        Assert.False(NewStation().Matches("zzz"));
    }

    [Fact]
    public void Matches_does_not_look_at_status()
    {
        Assert.False(NewStation().Matches("Blocked"));
    }

    [Fact]
    public void The_allowed_release_durations_are_the_two_in_the_design()
    {
        Assert.Equal([1, 10], Station.AllowedReleaseHours);
    }

    [Fact]
    public void IsReleaseExpired_is_false_for_a_blocked_station()
    {
        Assert.False(NewStation().IsReleaseExpired(Now));
    }
}
