using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebAPI.Application;
using WebAPI.Authorization;

namespace WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductController : ControllerBase
{
    private readonly ProductService productService_;

    public ProductController(ProductService productService)
    {
        productService_ = productService;
    }

    [HttpGet]
    public async Task<ActionResult<PageResult<ProductDTO>>> GetAll([FromQuery] ProductQueryParameters queryParameters)
        => Ok(await productService_.GetAllAsync(queryParameters));

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDTO>> GetById(int id)
    {
        var product = await productService_.GetByIdAsync(id);
        if (product is null)
            return this.ApiProblem(StatusCodes.Status404NotFound, "Product was not found.");

        return Ok(product);
    }

    [HttpPost]
    [Authorize(Roles = CurrentUser.AdminRole)]
    public async Task<ActionResult<ProductDTO>> Post(CreateProductDTO prodDTO)
    {
        var product = await productService_.AddAsync(prodDTO);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = CurrentUser.AdminRole)]
    public async Task<IActionResult> Put(int id, UpdateProductDTO prod)
    {
        var updated = await productService_.UpdateAsync(id, prod);
        return updated switch
        {
            UpdateProductResult.NotFound => this.ApiProblem(StatusCodes.Status404NotFound, "Product was not found."),
            UpdateProductResult.Conflict => this.ApiProblem(StatusCodes.Status409Conflict, "The product was updated by someone else. Retry the request."),
            _ => NoContent()
        };
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = CurrentUser.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await productService_.DeleteAsync(id);
        return result switch
        {
            DeleteProductResult.NotFound => this.ApiProblem(StatusCodes.Status404NotFound, "Product was not found."),
            DeleteProductResult.Assigned => this.ApiProblem(StatusCodes.Status409Conflict, "Product cannot be deleted while it is assigned to a user."),
            _ => NoContent()
        };
    }
}
