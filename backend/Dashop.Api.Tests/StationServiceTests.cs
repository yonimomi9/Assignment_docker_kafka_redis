using Dashop.Api.Models;
using Dashop.Api.Repositories.Interfaces;
using Dashop.Api.Services;

namespace Dashop.Api.Tests;

public class StationServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Station Blocked(int id) =>
        new(id, "mac" + id, "10.0.0." + id, "sw", "Windows machine", "New Device", "acl", StationStatus.Blocked, null);

    private static Station Released(int id, DateTimeOffset releasedAt, int hours)
    {
        var station = Blocked(id);
        station.Release(hours, releasedAt);
        return station;
    }

    private static (StationService Service, FakeStationRepository Repo) Create(params Station[] stations)
    {
        var repo = new FakeStationRepository(stations);
        return (new StationService(repo, new FixedTimeProvider(Now)), repo);
    }

    [Fact]
    public async Task Expired_release_is_set_back_to_blocked_and_saved()
    {
        var (service, repo) = Create(Blocked(1), Released(2, Now.AddHours(-3), hours: 1));

        var result = await service.GetStationsAsync(null);

        Assert.Equal(StationStatus.Blocked, result.Single(s => s.Id == 2).Status);
        Assert.Null(result.Single(s => s.Id == 2).ReleasedUntil);
        Assert.Equal([2], repo.Saved.Select(s => s.Id)); // only the expired one is saved
    }

    [Fact]
    public async Task Running_release_is_left_alone_and_nothing_is_saved()
    {
        var (service, repo) = Create(Released(1, Now.AddMinutes(-10), hours: 1));

        var result = await service.GetStationsAsync(null);

        Assert.Equal(StationStatus.Released, result.Single().Status);
        Assert.Empty(repo.Saved);
    }

    [Fact]
    public async Task Status_filter_returns_only_that_status()
    {
        var (service, _) = Create(Blocked(1), Blocked(2), Released(3, Now, hours: 10));

        Assert.Equal([1, 2], (await service.GetStationsAsync(StationStatus.Blocked)).Select(s => s.Id));
        Assert.Equal([3], (await service.GetStationsAsync(StationStatus.Released)).Select(s => s.Id));
        Assert.Equal(3, (await service.GetStationsAsync(null)).Count);
    }

    [Fact]
    public async Task Expiry_runs_before_the_filter_so_a_just_expired_station_counts_as_blocked()
    {
        var (service, _) = Create(Released(1, Now.AddHours(-3), hours: 1));

        Assert.Single(await service.GetStationsAsync(StationStatus.Blocked));
        Assert.Empty(await service.GetStationsAsync(StationStatus.Released));
    }

    [Fact]
    public async Task Search_filters_by_text_in_any_field()
    {
        var (service, _) = Create(Blocked(1), Blocked(12), Blocked(2));

        var result = await service.GetStationsAsync(null, "10.0.0.1");

        Assert.Equal([1, 12], result.Select(s => s.Id));
    }

    [Fact]
    public async Task Search_and_status_work_together()
    {
        var (service, _) = Create(Blocked(1), Released(2, Now, hours: 1), Blocked(3));

        Assert.Equal([2], (await service.GetStationsAsync(StationStatus.Released, "mac")).Select(s => s.Id));
        Assert.Equal([1, 3], (await service.GetStationsAsync(StationStatus.Blocked, "mac")).Select(s => s.Id));
        Assert.Empty(await service.GetStationsAsync(StationStatus.Released, "mac3"));
    }

    [Fact]
    public async Task Empty_search_returns_everything()
    {
        var (service, _) = Create(Blocked(1), Blocked(2));

        Assert.Equal(2, (await service.GetStationsAsync(null, "")).Count);
        Assert.Equal(2, (await service.GetStationsAsync(null, null)).Count);
    }

    [Fact]
    public async Task Expiry_still_runs_when_searching()
    {
        var (service, repo) = Create(Released(1, Now.AddHours(-3), hours: 1));

        var result = await service.GetStationsAsync(StationStatus.Blocked, "mac1");

        Assert.Single(result);
        Assert.Equal([1], repo.Saved.Select(s => s.Id));
    }

    private sealed class FakeStationRepository : IStationRepository
    {
        private readonly List<Station> _stations;
        public List<Station> Saved { get; } = [];

        public FakeStationRepository(IEnumerable<Station> stations) => _stations = [.. stations];

        public Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Station>>(_stations);

        public Task UpdateAsync(IEnumerable<Station> changed, CancellationToken ct = default)
        {
            Saved.AddRange(changed);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
