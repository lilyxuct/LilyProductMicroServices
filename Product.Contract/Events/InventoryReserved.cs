namespace Product.Contracts.Events
{
    public record InventoryReserved(Guid OrderId, Guid ProductId, int Quantity);
}