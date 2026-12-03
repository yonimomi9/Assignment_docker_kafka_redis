using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

/// <summary>
/// User administration. The role check is on the controller, so every users endpoint (also the ones added later)
/// is Admin-only by default. A logged-in non-Admin gets 403 ProblemDetails, no token gets 401.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;

    public UsersController(IUserService users)
    {
        _users = users;
    }

    /// <summary>
    /// One page of users. ?search= (Username, First name, Last name), ?sortBy=username, ?sortDir=asc|desc,
    /// ?page= (from 1), ?pageSize=10|25|50|100 (default 50). Invalid values give a 400.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<UserDto>>> Get(
        [FromQuery] string? search,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDir,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        if (!UserListQuery.TryCreate(search, sortBy, sortDir, page, pageSize, out var query, out var error))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The list options are not valid.",
                Detail = error,
            });
        }

        return Ok(await _users.GetUsersAsync(query, ct));
    }
}
