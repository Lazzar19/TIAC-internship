namespace WebAPI.Domain;

public class UserProduct
{
    public User User { get; set; } = null!;
    public Product Product { get; set; } = null!;
    
    public int UserID { get; set; }
    public int ProductID { get; set; }
    
    public int  NumberOfProducts { get; set; }

    public static UserProduct Open(int userId, int productId, int quantity)
        => new()
        {
            UserID = userId,
            ProductID = productId,
            NumberOfProducts = quantity
        };

    public void SetQuantity(int quantity)
    {
        NumberOfProducts = quantity;
    }
}