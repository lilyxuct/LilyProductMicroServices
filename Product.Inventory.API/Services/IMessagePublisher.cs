namespace Product.Inventory.API.Services
{
    public interface IMessagePublisher
    {
        Task PublishAsync<T>(T message, Guid? messageId = null) where T : class;
    }
}