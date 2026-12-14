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

    /// <summary>One user. 404 for an unknown id.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> GetById(int id, CancellationToken ct) =>
        Ok(await _users.GetByIdAsync(id, ct));

    /// <summary>Creates a user with the initial password from configuration. 201 with the new user; 409 on a duplicate.</summary>
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        var user = await _users.CreateAsync(request, ct);
        return Created($"/api/users/{user.Id}", user);
    }

    /// <summary>Updates the fields of the Edit dialog. 404 for an unknown id; 409 on a duplicate or for the last Admin.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, [FromBody] UpdateUserRequest request, CancellationToken ct) =>
        Ok(await _users.UpdateAsync(id, request, ct));

    /// <summary>Removes a user. 204; 404 for an unknown id; 409 for yourself or the last Admin.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _users.DeleteAsync(id, CurrentUserId(), ct);
        return NoContent();
    }

    /// <summary>The logged-in user's id, from the token's "sub" claim (written by TokenService).</summary>
    private int CurrentUserId() =>
        int.TryParse(User.FindFirst("sub")?.Value, out var id) ? id : 0;
}
