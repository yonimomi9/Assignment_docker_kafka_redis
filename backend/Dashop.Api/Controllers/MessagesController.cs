using Dashop.Api.Dtos;
using Dashop.Api.Models;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

/// <summary>The Message board. Any logged-in user can read it, only an Admin can write.</summary>
[ApiController]
[Authorize]
[Route("api/messages")]
public class MessagesController : ControllerBase
{
    private readonly IMessageService _messages;

    public MessagesController(IMessageService messages)
    {
        _messages = messages;
    }

    /// <summary>The newest messages first. ?limit= from 1 to 100 (default 50), otherwise 400.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> Get([FromQuery] int? limit, CancellationToken ct)
    {
        var count = limit ?? IMessageService.DefaultLimit;
        if (count is < 1 or > IMessageService.MaxLimit)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "The limit is not valid.",
                Detail = $"limit must be from 1 to {IMessageService.MaxLimit}.",
            });
        }

        return Ok(await _messages.GetLatestAsync(count, ct));
    }

    /// <summary>One message. 404 for an unknown id.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MessageDto>> GetById(int id, CancellationToken ct) =>
        Ok(await _messages.GetByIdAsync(id, ct));

    /// <summary>Creates a message. The server sets id and time. 201 with the new message.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<MessageDto>> Create([FromBody] SaveMessageRequest request, CancellationToken ct)
    {
        var message = await _messages.CreateAsync(request, ct);
        return Created($"/api/messages/{message.Id}", message);
    }

    /// <summary>Changes type and text. 404 for an unknown id.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<MessageDto>> Update(int id, [FromBody] SaveMessageRequest request, CancellationToken ct) =>
        Ok(await _messages.UpdateAsync(id, request, ct));

    /// <summary>Removes a message. 204; 404 for an unknown id.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _messages.DeleteAsync(id, ct);
        return NoContent();
    }
}
