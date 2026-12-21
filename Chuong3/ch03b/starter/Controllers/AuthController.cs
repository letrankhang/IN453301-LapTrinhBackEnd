using System.Security.Claims;
using EduHub.Api.Data;
using EduHub.Api.Dtos;
using EduHub.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(UserManager<ApplicationUser> users, ITokenService tokens) : ControllerBase
{
    /// <summary>Creates a login account in the Member role.</summary>
    [HttpPost("register")]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await users.FindByEmailAsync(email) is not null)
            return Problem(title: "Conflict", detail: $"The e-mail '{email}' is already registered.",
                statusCode: StatusCodes.Status409Conflict);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
        };
        var created = await users.CreateAsync(user, request.Password);   // Identity hashes the password
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors)
                ModelState.AddModelError(nameof(request.Password), error.Description);
            return ValidationProblem(ModelState);
        }

        await users.AddToRoleAsync(user, IdentitySeeder.MemberRole);
        return Created("/api/auth/me",
            new UserDto(user.Id, email, user.FirstName, user.LastName, [IdentitySeeder.MemberRole]));
    }

    /// <summary>Exchanges an e-mail and password for a short-lived access token.</summary>
    [HttpPost("login")]
    [ProducesResponseType<TokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !await users.CheckPasswordAsync(user, request.Password))
            // One answer for both cases: do not reveal which e-mails exist.
            return Problem(title: "Unauthorized", detail: "Wrong e-mail or password.",
                statusCode: StatusCodes.Status401Unauthorized);

        var token = await tokens.CreateAccessTokenAsync(user);
        return Ok(new TokenResponse(token.Token, token.ExpiresAt));
    }

    /// <summary>What the server learned about the caller from the validated token.</summary>
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public IActionResult Me() => Ok(new MeDto(
        User.FindFirstValue(ClaimTypes.NameIdentifier),
        User.FindFirstValue(ClaimTypes.Email),
        User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList(),
        User.IsInRole(IdentitySeeder.AdminRole)));
}
