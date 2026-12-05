using WebAPI.Domain;

namespace WebAPI.Application;

public enum ProductRemoval
{
    Removed,
    Missing,
    Blocked
}

public interface IProductRepository
{
    Task<PageResult<Product>> GetAllAsync(ProductQueryParameters queryParameters);
    Task<Product?> GetByIDAsync(int id);
    Task AddAsync(Product prod);
    Task<bool> UpdateAsync(Product prod);
    Task<bool> HasAssignmentsAsync(int id);
    Task<ProductRemoval> RemoveAsync(int id);
}
