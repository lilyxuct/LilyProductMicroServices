namespace Product.Contracts.Events
{
    public record InventoryRejected(Guid OrderId, Guid ProductId, int Quantity, string Reason);
}