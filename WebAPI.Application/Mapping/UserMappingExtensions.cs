using WebAPI.Domain;
namespace WebAPI.Application;

public static class UserMappingExtensions
{
    public static UserDTO ToDTO(this User user)
    {
        return new UserDTO
        {
            ID = user.ID,
            UserName = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
        };
    }

    public static UserProductDTO ToDTO(this UserProduct userProduct)
    {
        return new UserProductDTO
        {
            UserID = userProduct.UserID,
            ProductID = userProduct.ProductID,
            Quantity = userProduct.NumberOfProducts
        };
    }
}