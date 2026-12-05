namespace WebAPI.Domain;

public readonly record struct StockHold(int PreviousQuantity, int RequestedQuantity)
{
    public int Delta => RequestedQuantity - PreviousQuantity;

    public int AppliedStockDelta => -Delta;

    public int? RequiredStock => Delta > 0 ? Delta : null;

    public bool TryApply(Product product)
    {
        if (Delta > 0 && product.Stock < Delta)
            return false;

        product.Stock += AppliedStockDelta;
        product.RowVersion++;
        return true;
    }
}
