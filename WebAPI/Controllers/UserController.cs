using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Application;
using WebAPI.Authorization;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly UserAccountService userAccountService_;

    public UserController(UserAccountService userAccountService)
    {
        userAccountService_ = userAccountService;
    }

    [HttpGet]
    [Authorize(Roles = CurrentUser.AdminRole)]
    public async Task<ActionResult<PageResult<UserDTO>>> GetAll([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        => Ok(await userAccountService_.GetPageAsync(pageNumber, pageSize));

    [HttpGet("me")]
    public async Task<ActionResult<UserDTO>> Me()
    {
        if (!CurrentUser.TryGetId(User, out var userId))
            return this.ApiProblem(StatusCodes.Status401Unauthorized, "Authentication is required.");

        var user = await userAccountService_.GetByIdAsync(userId);
        if (user is null)
            return this.ApiProblem(StatusCodes.Status404NotFound, "User was not found.");

        return Ok(user);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDTO>> GetById(int id)
    {
        var denied = this.DenyUnlessOwnerOrAdmin(id);
        if (denied is not null)
            return denied;

        var user = await userAccountService_.GetByIdAsync(id);
        if (user is null)
            return this.ApiProblem(StatusCodes.Status404NotFound, "User was not found.");

        return Ok(user);
    }

    [HttpPost]
    [Authorize(Roles = CurrentUser.AdminRole)]
    public async Task<ActionResult<UserDTO>> Post(CreateUserDTO dto)
    {
        var registration = await userAccountService_.RegisterAsync(dto);
        if (registration.Status == RegisterUserResult.EmailTaken)
            return this.ApiProblem(StatusCodes.Status409Conflict, "Email already exists.");

        return CreatedAtAction(nameof(GetById), new { id = registration.User!.ID }, registration.User);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Put(int id, UpdateUserDTO dto)
    {
        var denied = this.DenyUnlessOwnerOrAdmin(id);
        if (denied is not null)
            return denied;

        var updated = await userAccountService_.UpdateAsync(id, dto);
        return updated switch
        {
            UpdateUserResult.NotFound => this.ApiProblem(StatusCodes.Status404NotFound, "User was not found."),
            UpdateUserResult.EmailTaken => this.ApiProblem(StatusCodes.Status409Conflict, "Email already exists."),
            _ => NoContent()
        };
    }

    [HttpPut("{id}/password")]
    public async Task<IActionResult> ChangePasswordAsync(int id, ChangePasswordDTO dto)
    {
        var denied = this.DenyUnlessOwnerOrAdmin(id);
        if (denied is not null)
            return denied;

        var changed = await userAccountService_.ChangePasswordAsync(id, dto);
        return changed switch
        {
            ChangePasswordResult.NotFound => this.ApiProblem(StatusCodes.Status404NotFound, "User was not found."),
            ChangePasswordResult.WrongPassword => this.ApiProblem(StatusCodes.Status400BadRequest, "Current password is incorrect"),
            _ => NoContent()
        };
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = CurrentUser.AdminRole)]
    public async Task<IActionResult> DeleteAsync(int id)
    {
        var deleted = await userAccountService_.DeleteAsync(id);
        if (deleted == DeleteUserResult.NotFound)
            return this.ApiProblem(StatusCodes.Status404NotFound, "User was not found.");

        return NoContent();
    }
}
