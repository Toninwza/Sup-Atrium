using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SupalaiPavilions.Api.Data;
using SupalaiPavilions.Api.DTOs;
using SupalaiPavilions.Api.Services;

namespace SupalaiPavilions.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController(AppDbContext db, TokenService tokenService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == request.Username);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid credentials." });

        var token = tokenService.GenerateToken(user);

        return Ok(new LoginResponse(token, user.Username, user.Role.ToString(), user.Id));
    }

    [HttpPost("prototype/{role}")]
    public async Task<IActionResult> PrototypeLogin(string role)
    {
        var username = role.ToLower() == "infraops" ? "infra.ops" : "general.user";
        var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);

        if (user is null)
            return NotFound(new { message = "Prototype user not found." });

        var token = tokenService.GenerateToken(user);
        return Ok(new LoginResponse(token, user.Username, user.Role.ToString(), user.Id));
    }
}
