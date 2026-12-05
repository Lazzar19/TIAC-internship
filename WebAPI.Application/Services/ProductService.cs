using WebAPI.Domain;

namespace WebAPI.Application;

public enum DeleteProductResult
{
    Deleted,
    NotFound,
    Assigned
}

public enum UpdateProductResult
{
    Updated,
    NotFound,
    Conflict
}

public sealed class ProductService
{
    private readonly IProductRepository _products;
    private readonly IProductCache _cache;

    public ProductService(IProductRepository products, IProductCache cache)
    {
        _products = products;
        _cache = cache;
    }

    public async Task<PageResult<ProductDTO>> GetAllAsync(ProductQueryParameters queryParameters)
    {
        var page = await ReadPageAsync(queryParameters);
        return new PageResult<ProductDTO>
        {
            Items = page.Items.Select(product => product.ToDTO()),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };
    }

    public async Task<ProductDTO?> GetByIdAsync(int id)
    {
        var product = await ReadAsync(id);
        return product?.ToDTO();
    }

    public async Task<ProductDTO> AddAsync(CreateProductDTO dto)
    {
        var product = dto.ToEntity();
        await _products.AddAsync(product);
        await _cache.TrySetItemAsync(product);
        await _cache.InvalidateListsAsync();
        return product.ToDTO();
    }

    public async Task<UpdateProductResult> UpdateAsync(int id, UpdateProductDTO dto)
    {
        var product = await _products.GetByIDAsync(id);
        if (product is null)
            return UpdateProductResult.NotFound;

        product.ChangeDetails(dto.Name, dto.Description, dto.Price);
        var updated = await _products.UpdateAsync(product);
        if (!updated)
            return UpdateProductResult.Conflict;

        var stored = await _products.GetByIDAsync(product.ID);
        if (stored is not null)
            await _cache.TrySetItemAsync(stored);
        await _cache.InvalidateListsAsync();
        return UpdateProductResult.Updated;
    }

    public async Task<DeleteProductResult> DeleteAsync(int id)
    {
        if (!Product.CanBeRemoved(await _products.HasAssignmentsAsync(id)))
            return DeleteProductResult.Assigned;

        var removal = await _products.RemoveAsync(id);
        if (removal == ProductRemoval.Blocked)
            return DeleteProductResult.Assigned;
        if (removal != ProductRemoval.Removed)
            return DeleteProductResult.NotFound;

        await _cache.InvalidateAsync(id);
        return DeleteProductResult.Deleted;
    }

    private async Task<PageResult<Product>> ReadPageAsync(ProductQueryParameters queryParameters)
    {
        var cached = await _cache.TryGetListAsync(queryParameters);
        if (cached.Status == CacheReadStatus.Hit && cached.Value is not null)
            return cached.Value;

        var result = await _products.GetAllAsync(queryParameters);
        if (cached.Status == CacheReadStatus.Miss && cached.Version is not null)
            await _cache.TrySetListAsync(queryParameters, result, cached.Version);

        return result;
    }

    private async Task<Product?> ReadAsync(int id)
    {
        var cached = await _cache.TryGetItemAsync(id);
        if (cached.Status == CacheReadStatus.Hit)
            return cached.Value;

        var product = await _products.GetByIDAsync(id);
        if (product is not null && cached.Status == CacheReadStatus.Miss)
            await _cache.TrySetItemAsync(product);

        return product;
    }
}
