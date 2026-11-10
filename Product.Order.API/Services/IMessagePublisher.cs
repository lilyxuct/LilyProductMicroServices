namespace Product.Order.API.Services
{
    public interface IMessagePublisher
    {
        Task PublishAsync<T>(T message, System.Guid? messageId = null) where T : class;
    }
}
