using Dashop.Api.Dtos;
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

    private static Station Make(
        int id, string mac = "m", string ip = "10.0.0.1", string sw = "sw", string os = "os", string faculty = "f", string block = "acl") =>
        new(id, mac, ip, sw, os, faculty, block, StationStatus.Blocked, null);

    private static IEnumerable<int> Ids(IEnumerable<StationDto> stations) => stations.Select(s => s.Id);

    [Fact]
    public async Task Default_order_is_mac_ascending_whatever_the_file_order()
    {
        var (service, _) = Create(Make(1, mac: "cc"), Make(2, mac: "aa"), Make(3, mac: "bb"));

        Assert.Equal([2, 3, 1], Ids(await service.GetStationsAsync(null)));
        Assert.Equal([2, 3, 1], Ids(await service.GetStationsAsync(null, null, null)));
    }

    [Fact]
    public async Task Ip_sorts_by_number_not_by_text()
    {
        var (service, _) = Create(
            Make(1, ip: "10.20.0.11"), Make(2, ip: "10.20.0.2"), Make(3, ip: "10.100.0.1"), Make(4, ip: "10.20.0.1"));

        var asc = await service.GetStationsAsync(null, null, new StationSortOptions(StationSortBy.Ip, SortDirection.Asc));
        var desc = await service.GetStationsAsync(null, null, new StationSortOptions(StationSortBy.Ip, SortDirection.Desc));

        Assert.Equal([4, 2, 1, 3], Ids(asc));   // .0.1, .0.2, .0.11, 100.0.1
        Assert.Equal([3, 1, 2, 4], Ids(desc));
    }

    [Fact]
    public async Task Descending_is_the_reverse_of_ascending()
    {
        var (service, _) = Create(Make(1, mac: "bb"), Make(2, mac: "cc"), Make(3, mac: "aa"));

        var asc = await service.GetStationsAsync(null, null, new(StationSortBy.Mac, SortDirection.Asc));
        var desc = await service.GetStationsAsync(null, null, new(StationSortBy.Mac, SortDirection.Desc));

        Assert.Equal([3, 1, 2], Ids(asc));
        Assert.Equal([2, 1, 3], Ids(desc));
    }

    [Fact]
    public async Task Text_sort_ignores_upper_and_lower_case()
    {
        var (service, _) = Create(Make(1, os: "windows"), Make(2, os: "Apple"), Make(3, os: "Linux"));

        var result = await service.GetStationsAsync(null, null, new(StationSortBy.OperatingSystem, SortDirection.Asc));

        Assert.Equal([2, 3, 1], Ids(result));
    }

    [Theory]
    [InlineData(StationSortBy.Mac)]
    [InlineData(StationSortBy.SwitchDetails)]
    [InlineData(StationSortBy.OperatingSystem)]
    [InlineData(StationSortBy.Faculty)]
    [InlineData(StationSortBy.BlockType)]
    public async Task Every_text_column_sorts_by_its_own_field(StationSortBy by)
    {
        // Station 1 has the largest value in the sorted column only; all other columns say the opposite.
        Station Build(int id, string big, string small) => by switch
        {
            StationSortBy.Mac => Make(id, mac: big, sw: small, os: small, faculty: small, block: small),
            StationSortBy.SwitchDetails => Make(id, mac: small, sw: big, os: small, faculty: small, block: small),
            StationSortBy.OperatingSystem => Make(id, mac: small, sw: small, os: big, faculty: small, block: small),
            StationSortBy.Faculty => Make(id, mac: small, sw: small, os: small, faculty: big, block: small),
            _ => Make(id, mac: small, sw: small, os: small, faculty: small, block: big),
        };
        var (service, _) = Create(Build(1, "z", "a"), Build(2, "a", "z"));

        var result = await service.GetStationsAsync(null, null, new(by, SortDirection.Asc));

        Assert.Equal([2, 1], Ids(result));
    }

    [Fact]
    public async Task Equal_values_keep_a_steady_order_by_id()
    {
        var (service, _) = Create(Make(3, faculty: "x"), Make(1, faculty: "x"), Make(2, faculty: "x"));

        var result = await service.GetStationsAsync(null, null, new(StationSortBy.Faculty, SortDirection.Desc));

        Assert.Equal([1, 2, 3], Ids(result));
    }

    [Fact]
    public async Task Sort_works_together_with_status_and_search()
    {
        var released = Make(4, ip: "10.0.0.4", block: "acl");
        released.Release(1, Now);
        var (service, _) = Create(
            Make(1, ip: "10.0.0.11", block: "acl"),
            Make(2, ip: "10.0.0.2", block: "acl"),
            Make(3, ip: "10.0.0.3", block: "Port Block"),
            released);

        var result = await service.GetStationsAsync(
            StationStatus.Blocked, "acl", new StationSortOptions(StationSortBy.Ip, SortDirection.Desc));

        Assert.Equal([1, 2], Ids(result)); // station 3 does not match, station 4 is Released
    }

    private static ReleaseStationsRequest Release(int hours, params int[] ids) => new() { Ids = [.. ids], Hours = hours };

    [Fact]
    public async Task Release_releases_blocked_stations_until_now_plus_the_hours()
    {
        var (service, repo) = Create(Blocked(1), Blocked(2));

        var result = await service.ReleaseAsync(Release(10, 1, 2));

        Assert.Equal(2, result.ReleasedCount);
        Assert.Empty(result.SkippedIds);
        Assert.All(repo.Saved, s =>
        {
            Assert.Equal(StationStatus.Released, s.Status);
            Assert.Equal(Now.AddHours(10), s.ReleasedUntil); // the fixed clock, not the real time
        });
    }

    [Fact]
    public async Task Release_saves_all_changes_in_one_repository_call()
    {
        var (service, repo) = Create(Blocked(1), Blocked(2), Blocked(3));

        await service.ReleaseAsync(Release(1, 1, 2, 3));

        Assert.Equal(1, repo.UpdateCalls);
        Assert.Equal([1, 2, 3], repo.Saved.Select(s => s.Id));
    }

    [Fact]
    public async Task Release_renews_a_running_release_with_a_new_end_time_counted_from_now()
    {
        var running = Released(2, Now.AddMinutes(-10), hours: 1); // would end in 50 minutes
        var (service, repo) = Create(Blocked(1), running);

        var result = await service.ReleaseAsync(Release(10, 1, 2));

        Assert.Equal(2, result.ReleasedCount);
        Assert.Empty(result.SkippedIds);
        Assert.Equal([1, 2], repo.Saved.Select(s => s.Id));
        Assert.Equal(StationStatus.Released, running.Status);
        Assert.Equal(Now.AddHours(10), running.ReleasedUntil); // now + 10 hours, not the old end time + 10
    }

    [Fact]
    public async Task Release_renews_from_1_hour_to_10_hours()
    {
        var (service, repo) = Create(Released(1, Now, hours: 1));

        var result = await service.ReleaseAsync(Release(10, 1));

        Assert.Equal(1, result.ReleasedCount);
        Assert.Equal(Now.AddHours(10), repo.Saved.Single().ReleasedUntil);
    }

    [Fact]
    public async Task Release_renews_from_10_hours_to_1_hour_and_the_release_becomes_shorter_on_purpose()
    {
        var (service, repo) = Create(Released(1, Now, hours: 10));

        var result = await service.ReleaseAsync(Release(1, 1));

        Assert.Equal(1, result.ReleasedCount);
        Assert.Equal(Now.AddHours(1), repo.Saved.Single().ReleasedUntil); // earlier than the old end time (now + 10 h)
    }

    [Fact]
    public async Task Release_renews_in_one_repository_call_for_a_mix_of_blocked_and_released_stations()
    {
        var (service, repo) = Create(Blocked(1), Released(2, Now, hours: 10), Released(3, Now.AddHours(-3), hours: 1));

        var result = await service.ReleaseAsync(Release(1, 1, 2, 3));

        Assert.Equal(3, result.ReleasedCount);
        Assert.Equal(1, repo.UpdateCalls);
        Assert.All(repo.Saved, s => Assert.Equal(Now.AddHours(1), s.ReleasedUntil));
    }

    [Fact]
    public async Task Release_skips_unknown_ids_without_an_error()
    {
        var (service, _) = Create(Blocked(1));

        var result = await service.ReleaseAsync(Release(1, 1, 999));

        Assert.Equal(1, result.ReleasedCount);
        Assert.Equal([999], result.SkippedIds);
    }

    [Fact]
    public async Task Release_counts_duplicate_ids_once()
    {
        var (service, repo) = Create(Blocked(1));

        var result = await service.ReleaseAsync(Release(1, 1, 1, 1));

        Assert.Equal(1, result.ReleasedCount);
        Assert.Empty(result.SkippedIds);
        Assert.Single(repo.Saved);
    }

    [Fact]
    public async Task Release_does_not_save_when_every_id_is_unknown()
    {
        var (service, repo) = Create(Blocked(1), Released(2, Now, hours: 1));

        var result = await service.ReleaseAsync(Release(1, 998, 999));

        Assert.Equal(0, result.ReleasedCount);
        Assert.Equal([998, 999], result.SkippedIds);
        Assert.Equal(0, repo.UpdateCalls);
        Assert.Empty(repo.Saved);
    }

    [Fact]
    public async Task Release_treats_a_release_that_has_run_out_like_any_other_station()
    {
        var (service, repo) = Create(Released(1, Now.AddHours(-3), hours: 1));

        var result = await service.ReleaseAsync(Release(10, 1));

        Assert.Equal(1, result.ReleasedCount);
        Assert.Empty(result.SkippedIds);
        Assert.Equal(Now.AddHours(10), repo.Saved.Single().ReleasedUntil);
    }

    [Fact]
    public async Task Release_uses_the_injected_clock_for_the_new_end_time()
    {
        var (service, repo) = Create(Released(1, Now, hours: 1));

        await service.ReleaseAsync(Release(10, 1));

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 22, 0, 0, TimeSpan.Zero), repo.Saved.Single().ReleasedUntil); // Now + 10 h
    }

    [Fact]
    public async Task Released_stations_show_up_in_the_Released_list_with_the_new_end_time()
    {
        var (service, _) = Create(Blocked(1), Blocked(2));

        await service.ReleaseAsync(Release(1, 1));

        var released = await service.GetStationsAsync(StationStatus.Released);
        var station = Assert.Single(released);
        Assert.Equal(1, station.Id);
        Assert.Equal(Now.AddHours(1), station.ReleasedUntil);
        Assert.Equal([2], (await service.GetStationsAsync(StationStatus.Blocked)).Select(s => s.Id));
    }

    private sealed class FakeStationRepository : IStationRepository
    {
        private readonly List<Station> _stations;
        public List<Station> Saved { get; } = [];
        public int UpdateCalls { get; private set; }

        public FakeStationRepository(IEnumerable<Station> stations) => _stations = [.. stations];

        public Task<IReadOnlyList<Station>> GetAllAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Station>>(_stations);

        public Task UpdateAsync(IEnumerable<Station> changed, CancellationToken ct = default)
        {
            UpdateCalls++;
            Saved.AddRange(changed);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
