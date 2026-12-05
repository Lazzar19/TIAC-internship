using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebAPI.Application;
using WebAPI.Authorization;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserAccountService userAccountService_;
    private readonly AuthService authService_;

    public AuthController(UserAccountService userAccountService, AuthService authService)
    {
        userAccountService_ = userAccountService;
        authService_ = authService;
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<UserDTO>> Register(CreateUserDTO dto)
    {
        var registration = await userAccountService_.RegisterAsync(dto);
        if (registration.Status == RegisterUserResult.EmailTaken)
            return this.ApiProblem(StatusCodes.Status409Conflict, "Email already exists.");

        return CreatedAtAction(
            nameof(UserController.GetById),
            "User",
            new { id = registration.User!.ID },
            registration.User);
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponseDTO>> Login(LoginDTO dto)
    {
        var session = await authService_.LoginAsync(dto);
        if (session is null)
            return this.ApiProblem(StatusCodes.Status401Unauthorized, "Invalid email or password");

        return Ok(session);
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponseDTO>> Refresh(RefreshRequestDTO dto)
    {
        var session = await authService_.RefreshAsync(dto);
        if (session is null)
            return this.ApiProblem(StatusCodes.Status401Unauthorized, "Invalid or expired refresh token");

        return Ok(session);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        if (!CurrentUser.TryGetId(User, out var userId))
            return this.ApiProblem(StatusCodes.Status401Unauthorized, "Authentication is required.");

        await authService_.LogoutAsync(userId);
        return NoContent();
    }
}
