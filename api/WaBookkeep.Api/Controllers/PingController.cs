using Microsoft.AspNetCore.Mvc;

namespace WaBookkeep.Api.Controllers;

[ApiController]
public class PingController : ControllerBase
{
    [HttpGet("ping")]
    public IActionResult Ping()
    {
        return Ok("Alive!");
    }
}