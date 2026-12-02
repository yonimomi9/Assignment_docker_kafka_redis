using Dashop.Api.Controllers;
using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;
using System.ComponentModel.DataAnnotations;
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

    [Fact]
    public async Task Release_passes_the_request_to_the_service_and_returns_its_answer()
    {
        var service = new FakeStationService();
        var controller = new StationsController(service);
        var request = new ReleaseStationsRequest { Ids = [1, 2], Hours = 10 };

        var result = await controller.Release(request, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(new ReleaseStationsResponse(2, []), ok.Value);
        Assert.Same(request, service.Released);
    }

    // The [ApiController] attribute turns these validation errors into a 400 ProblemDetails before the action runs.
    private static List<ValidationResult> Validate(ReleaseStationsRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void Release_request_accepts_the_two_durations_of_the_design(int hours)
    {
        Assert.Empty(Validate(new ReleaseStationsRequest { Ids = [1], Hours = hours }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(24)]
    public void Release_request_rejects_other_hours(int hours)
    {
        var errors = Validate(new ReleaseStationsRequest { Ids = [1], Hours = hours });

        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ReleaseStationsRequest.Hours)));
    }

    [Fact]
    public void Release_request_rejects_missing_or_empty_ids()
    {
        Assert.NotEmpty(Validate(new ReleaseStationsRequest { Ids = null, Hours = 1 }));
        Assert.NotEmpty(Validate(new ReleaseStationsRequest { Ids = [], Hours = 1 }));
    }

    [Fact]
    public void Release_request_allows_500_ids_but_not_501()
    {
        Assert.Empty(Validate(new ReleaseStationsRequest { Ids = [.. Enumerable.Range(1, 500)], Hours = 1 }));
        Assert.NotEmpty(Validate(new ReleaseStationsRequest { Ids = [.. Enumerable.Range(1, 501)], Hours = 1 }));
    }

    [Fact]
    public void Release_request_does_not_complain_about_duplicate_ids()
    {
        Assert.Empty(Validate(new ReleaseStationsRequest { Ids = [1, 1, 2, 2], Hours = 1 }));
    }

    private sealed class FakeStationService : IStationService
    {
        public bool WasCalled { get; private set; }
        public StationStatus? Status { get; private set; }
        public string? Search { get; private set; }
        public StationSortOptions? Sort { get; private set; }
        public ReleaseStationsRequest? Released { get; private set; }

        public Task<IReadOnlyList<StationDto>> GetStationsAsync(
            StationStatus? status, string? search = null, StationSortOptions? sort = null, CancellationToken ct = default)
        {
            WasCalled = true;
            Status = status;
            Search = search;
            Sort = sort;
            return Task.FromResult<IReadOnlyList<StationDto>>([]);
        }

        public Task<ReleaseStationsResponse> ReleaseAsync(ReleaseStationsRequest request, CancellationToken ct = default)
        {
            Released = request;
            return Task.FromResult(new ReleaseStationsResponse(request.Ids!.Count, []));
        }
    }
}
