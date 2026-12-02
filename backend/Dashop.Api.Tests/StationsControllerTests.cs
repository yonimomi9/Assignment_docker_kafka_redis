using Dashop.Api.Controllers;
using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Tests;

public class StationsControllerTests
{
    [Fact]
    public async Task Search_longer_than_100_characters_gives_400_problem_details()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        var result = await controller.Get(null, new string('a', 101), null, null, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(bad.Value);
        Assert.Equal(400, problem.Status);
        Assert.False(service.WasCalled);
    }

    [Fact]
    public async Task Search_of_exactly_100_characters_is_accepted()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        var result = await controller.Get(null, new string('a', 100), null, null, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.True(service.WasCalled);
    }

    [Fact]
    public async Task Search_is_trimmed_before_it_goes_to_the_service()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        await controller.Get(StationStatus.Blocked, "  acl  ", null, null, CancellationToken.None);

        Assert.Equal("acl", service.Search);
        Assert.Equal(StationStatus.Blocked, service.Status);
    }

    [Fact]
    public async Task Spaces_do_not_count_towards_the_length_limit()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        var result = await controller.Get(null, "  " + new string('a', 100) + "  ", null, null, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
    }

    [Fact]
    public async Task Sort_options_are_parsed_and_passed_to_the_service_as_a_typed_value()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        await controller.Get(null, null, "IP", "desc", CancellationToken.None);

        Assert.Equal(new StationSortOptions(StationSortBy.Ip, SortDirection.Desc), service.Sort);
    }

    [Fact]
    public async Task Nothing_sent_means_mac_ascending()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        await controller.Get(null, null, null, null, CancellationToken.None);

        Assert.Equal(StationSortOptions.Default, service.Sort);
        Assert.Equal(new StationSortOptions(StationSortBy.Mac, SortDirection.Asc), service.Sort);
    }

    [Theory]
    [InlineData("status", null)]      // not a sortable column
    [InlineData("1", null)]           // a number is not a column name
    [InlineData("ip;drop", null)]
    [InlineData("ip", "up")]          // wrong direction
    public async Task Invalid_sort_gives_400_problem_details_and_the_service_is_not_called(string sortBy, string? sortDir)
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        var result = await controller.Get(null, null, sortBy, sortDir, CancellationToken.None);

        var bad = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, Assert.IsType<ProblemDetails>(bad.Value).Status);
        Assert.False(service.WasCalled);
    }

    private sealed class FakeStationService : IStationService
    {
        public bool WasCalled { get; private set; }
        public StationStatus? Status { get; private set; }
        public string? Search { get; private set; }
        public StationSortOptions? Sort { get; private set; }

        public Task<IReadOnlyList<StationDto>> GetStationsAsync(
            StationStatus? status, string? search = null, StationSortOptions? sort = null, CancellationToken ct = default)
        {
            WasCalled = true;
            Status = status;
            Search = search;
            Sort = sort;
            return Task.FromResult<IReadOnlyList<StationDto>>([]);
        }
    }
}
