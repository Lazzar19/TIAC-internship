using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Application;
using WebAPI.Authorization;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/users/{userId}/products")]
[Authorize]
public class UserProductController : ControllerBase
{
    private readonly AssignmentService assignmentService_;

    public UserProductController(AssignmentService assignmentService)
    {
        assignmentService_ = assignmentService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserProductDTO>>> GetByUserIDAsync(int userId)
    {
        var denied = this.DenyUnlessOwnerOrAdmin(userId);
        if (denied is not null)
            return denied;

        return Ok(await assignmentService_.GetByUserIdAsync(userId));
    }

    /// <summary>
    /// Sets the total quantity of this product owned by the user.
    /// Quantity replaces the previous total. It is not added to it.
    /// </summary>
    [HttpPost]
    [EndpointDescription("Quantity is the new total owned by this user, not an increment. Sending 2 after 5 sets the owned quantity to 2 and returns 3 units to stock.")]
    public async Task<ActionResult<UserProductDTO>> Assign(int userId, AssignProductToUserDTO dto)
    {
        var denied = this.DenyUnlessOwnerOrAdmin(userId);
        if (denied is not null)
            return denied;

        var outcome = await assignmentService_.AssignAsync(userId, dto.ProductID, dto.Quantity);
        return outcome.Result switch
        {
            AssignProductResult.UserNotFound => this.ApiProblem(StatusCodes.Status404NotFound, $"User with ID: {userId} cannot be found"),
            AssignProductResult.ProductNotFound => this.ApiProblem(StatusCodes.Status404NotFound, $"Product with ID: {dto.ProductID} cannot be found"),
            AssignProductResult.InsufficientStock => this.ApiProblem(StatusCodes.Status400BadRequest, $"Product with ID: {dto.ProductID} has insufficient stock"),
            AssignProductResult.Conflict => this.ApiProblem(StatusCodes.Status409Conflict, "The product changed while assigning. Retry the request."),
            _ => Ok(outcome.Assignment)
        };
    }

    [HttpDelete("{productId}")]
    public async Task<IActionResult> DeleteAsync(int userId, int productID)
    {
        var denied = this.DenyUnlessOwnerOrAdmin(userId);
        if (denied is not null)
            return denied;

        var deleted = await assignmentService_.UnassignAsync(userId, productID);
        if (!deleted)
            return this.ApiProblem(StatusCodes.Status404NotFound, "Assignment was not found.");

        return NoContent();
    }
}
