using Microsoft.AspNetCore.Mvc;

namespace Dashop.Api.Controllers;

/// <summary>Temporary (Stage 0): proves the client can reach the server.</summary>
[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok" });
}
