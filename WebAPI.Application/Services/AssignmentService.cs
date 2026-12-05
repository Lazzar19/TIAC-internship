using WebAPI.Domain;

namespace WebAPI.Application;

public readonly record struct AssignmentOutcome(AssignProductResult Result, UserProductDTO? Assignment);

public sealed class AssignmentService
{
    private readonly IUserProductRepository _assignments;
    private readonly IProductCache _cache;

    public AssignmentService(IUserProductRepository assignments, IProductCache cache)
    {
        _assignments = assignments;
        _cache = cache;
    }

    public async Task<IReadOnlyList<UserProductDTO>> GetByUserIdAsync(int userId)
    {
        var items = await _assignments.GetByUserIDAsync(userId);
        return items
            .Where(item => item is not null)
            .Select(item => item!.ToDTO())
            .ToList();
    }

    public async Task<AssignmentOutcome> AssignAsync(int userId, int productId, int quantity)
    {
        var result = await _assignments.AssignAsync(userId, productId, quantity);
        if (result != AssignProductResult.Success)
            return new AssignmentOutcome(result, null);

        await _cache.InvalidateAsync(productId);
        var assignment = await _assignments.GetAsync(userId, productId);
        return new AssignmentOutcome(result, assignment?.ToDTO());
    }

    public async Task<bool> UnassignAsync(int userId, int productId)
    {
        var existing = await _assignments.GetAsync(userId, productId);
        if (existing is null)
            return false;

        var deleted = await _assignments.DeleteAsync(existing);
        if (deleted)
            await _cache.InvalidateAsync(existing.ProductID);
        return deleted;
    }
}
