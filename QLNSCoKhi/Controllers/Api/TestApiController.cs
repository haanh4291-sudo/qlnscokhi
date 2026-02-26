using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QLNSCoKhi.Controllers.Api;

[ApiController]
[Route("api/test")]
public class TestApiController : ControllerBase
{
    [HttpGet("public")]
    [AllowAnonymous]
    public IActionResult Public() => Ok("OK - public");

    [HttpGet("admin")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    public IActionResult Admin() => Ok("OK - Admin role");

    [HttpGet("hr")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "HR")]
    public IActionResult Hr() => Ok("OK - HR role");

    [HttpGet("cb")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "CB")]
    public IActionResult Cb() => Ok("OK - CB role");

    [HttpGet("qd")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "QD")]
    public IActionResult Qd() => Ok("OK - QD role");

    [HttpGet("nv")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "NV")]
    public IActionResult Nv() => Ok("OK - NV role");
}
