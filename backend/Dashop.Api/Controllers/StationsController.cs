using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stations")]
public class StationsController : ControllerBase
{
    private readonly IStationService _stations;

    public StationsController(IStationService stations)
    {
        _stations = stations;
    }

    /// <summary>Lists stations. Optional ?status=Blocked or ?status=Released. A wrong value gives a 400.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StationDto>>> Get([FromQuery] StationStatus? status, CancellationToken ct) =>
        Ok(await _stations.GetStationsAsync(status, ct));
}
