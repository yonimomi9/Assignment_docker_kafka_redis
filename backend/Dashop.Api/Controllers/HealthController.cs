using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

/// <summary>Temporary (Stage 0/1): proves the client can reach the server.</summary>
[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok" });

    /// <summary>Temporary (Stage 1): lets us check that a token is required and accepted.</summary>
    [Authorize]
    [HttpGet("secure")]
    public IActionResult Secure() => Ok(new { status = "ok", user = User.Identity?.Name });
}
