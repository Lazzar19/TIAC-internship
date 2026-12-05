namespace WebAPI.Domain;

public class Product
{
    public int ID { get; set; }
    public string Name { get; set; } = String.Empty;
    public decimal Price  { get; set; }
    public String? Description { get; set; } = String.Empty;
    public int Stock { get; set; }
    public long RowVersion { get; set; }
    public DateTime CreatedAt { get; set; }

    public static Product Create(string name, string? description, decimal price, int stock)
        => new()
        {
            Name = name,
            Description = description,
            Price = price,
            Stock = stock
        };

    public static bool CanBeRemoved(bool hasAssignments) => !hasAssignments;

    public void ChangeDetails(string name, string? description, decimal price)
    {
        Name = name;
        Description = description;
        Price = price;
    }

    public void ReturnStock(int quantity)
    {
        Stock += quantity;
        RowVersion++;
    }
}