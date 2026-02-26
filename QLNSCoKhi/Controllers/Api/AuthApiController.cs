using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using QLNSCoKhi.Models.Dto;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace QLNSCoKhi.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IConfiguration _config;

    public AuthApiController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        IConfiguration config)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _config = config;
    }

    /// <summary>
    /// POST /api/auth/login
    /// Body: { "userName": "minhgiaha@gmail.com", "password": "admin12345" }
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto req)
    {
        if (string.IsNullOrWhiteSpace(req.UserName) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest("Thiếu userName hoặc password.");

        // Cho phép login bằng username hoặc email
        var user = await _userManager.FindByNameAsync(req.UserName)
                   ?? await _userManager.FindByEmailAsync(req.UserName);

        if (user == null) return Unauthorized("Sai tài khoản hoặc mật khẩu.");

        // Check password (không lockout)
        var ok = await _signInManager.CheckPasswordSignInAsync(user, req.Password, lockoutOnFailure: false);
        if (!ok.Succeeded) return Unauthorized("Sai tài khoản hoặc mật khẩu.");

        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        var jwt = _config.GetSection("Jwt");
        var key = jwt["Key"];
        var issuer = jwt["Issuer"];
        var audience = jwt["Audience"];
        var expMinutesStr = jwt["ExpireMinutes"];

        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            return StatusCode(500, "JWT Key thiếu hoặc quá ngắn (>= 32 ký tự).");
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
            return StatusCode(500, "JWT Issuer/Audience chưa cấu hình trong appsettings.json.");

        var expMinutes = 60;
        _ = int.TryParse(expMinutesStr, out expMinutes);
        if (expMinutes <= 0) expMinutes = 60;

        // Claims cơ bản
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? req.UserName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Đưa roles vào token -> dùng cho [Authorize(Roles="Admin")]...
        foreach (var r in roles)
            claims.Add(new Claim(ClaimTypes.Role, r));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expMinutes),
            signingCredentials: creds);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new LoginResponseDto
        {
            AccessToken = accessToken,
            ExpiresInSeconds = expMinutes * 60,
            UserName = user.UserName ?? user.Email ?? req.UserName,
            Roles = roles
        });
    }

    /// <summary>
    /// GET /api/auth/me
    /// Header: Authorization: Bearer {token}
    /// </summary>
    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        return Ok(new
        {
            userName = user.UserName,
            email = user.Email,
            roles
        });
    }
}
