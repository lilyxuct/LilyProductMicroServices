namespace Product.Contracts.Events
{
    public record InventoryReleased(Guid OrderId, Guid ProductId, int Quantity);
}