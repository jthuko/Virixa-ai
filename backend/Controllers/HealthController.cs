using Microsoft.AspNetCore.Mvc;

namespace Virixa.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", service = "Virixa API" });
}
