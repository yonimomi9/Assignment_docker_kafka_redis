using Dashop.Api.Dtos;
using Dashop.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

/// <summary>The Message board. Any logged-in user can read it.</summary>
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
}
