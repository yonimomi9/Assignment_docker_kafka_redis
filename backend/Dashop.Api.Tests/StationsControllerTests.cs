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

        var result = await controller.Get(null, new string('a', 101), CancellationToken.None);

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

        var result = await controller.Get(null, new string('a', 100), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.True(service.WasCalled);
    }

    [Fact]
    public async Task Search_is_trimmed_before_it_goes_to_the_service()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        await controller.Get(StationStatus.Blocked, "  acl  ", CancellationToken.None);

        Assert.Equal("acl", service.Search);
        Assert.Equal(StationStatus.Blocked, service.Status);
    }

    [Fact]
    public async Task Spaces_do_not_count_towards_the_length_limit()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);

        var result = await controller.Get(null, "  " + new string('a', 100) + "  ", CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
    }

    private sealed class FakeStationService : IStationService
    {
        public bool WasCalled { get; private set; }
        public StationStatus? Status { get; private set; }
        public string? Search { get; private set; }

        public Task<IReadOnlyList<StationDto>> GetStationsAsync(
            StationStatus? status, string? search = null, CancellationToken ct = default)
        {
            WasCalled = true;
            Status = status;
            Search = search;
            return Task.FromResult<IReadOnlyList<StationDto>>([]);
        }
    }
}
