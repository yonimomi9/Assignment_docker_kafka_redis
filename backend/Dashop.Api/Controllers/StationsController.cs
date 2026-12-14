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
    public const int MaxSearchLength = 100;

    private readonly IStationService _stations;

    public StationsController(IStationService stations)
    {
        _stations = stations;
    }

    /// <summary>
    /// Lists stations. Optional ?status=Blocked or ?status=Released (a wrong value gives a 400)
    /// and ?search=text (trimmed, at most 100 characters, otherwise 400).
    /// ?sortBy=mac|ip|switchDetails|operatingSystem|faculty|blockType and ?sortDir=asc|desc (default: mac, asc).
    /// Any other sort value gives a 400.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StationDto>>> Get(
        [FromQuery] StationStatus? status,
        [FromQuery] string? search,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDir,
        CancellationToken ct)
    {
        var text = search?.Trim();
        if (text is { Length: > MaxSearchLength })
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The search text is too long.",
                Detail = $"The search text can have at most {MaxSearchLength} characters.",
            });
        }

        if (!StationSortOptions.TryParse(sortBy, sortDir, out var sort, out var sortError))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The sort options are not valid.",
                Detail = sortError,
            });
        }

        return Ok(await _stations.GetStationsAsync(status, text, sort, ct));
    }

    /// <summary>
    /// Releases stations for 1 or 10 hours, counted from now. Body: { ids, hours }. Invalid input gives a 400.
    /// A station that is already Released is renewed (new end time). Unknown ids are skipped and listed in the answer.
    /// </summary>
    [HttpPost("release")]
    public async Task<ActionResult<ReleaseStationsResponse>> Release([FromBody] ReleaseStationsRequest request, CancellationToken ct) =>
        Ok(await _stations.ReleaseAsync(request, ct));

    /// <summary>One station. 404 for an unknown id.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<StationDto>> GetById(int id, CancellationToken ct) =>
        Ok(await _stations.GetByIdAsync(id, ct));

    /// <summary>Creates a Blocked station. 201 with the new station; 409 for a used MAC.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<StationDto>> Create([FromBody] SaveStationRequest request, CancellationToken ct)
    {
        var station = await _stations.CreateAsync(request, ct);
        return Created($"/api/stations/{station.Id}", station);
    }

    /// <summary>Changes the details, not status or release time. 404 / 409.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<StationDto>> Update(int id, [FromBody] SaveStationRequest request, CancellationToken ct) =>
        Ok(await _stations.UpdateAsync(id, request, ct));

    /// <summary>Removes a station. 204; 404 for an unknown id.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _stations.DeleteAsync(id, ct);
        return NoContent();
    }
}
