using Testcontainers.RabbitMq;

namespace SagaIntegrationTest.Infrastructure;

public sealed class RabbitMqFixture : IAsyncLifetime
{
    public const string UserName = "mtuser";
    public const string Password = "mtpass";

    private readonly RabbitMqContainer _container = new RabbitMqBuilder()
        .WithImage("rabbitmq:4.2-management")
        .WithUsername(UserName)
        .WithPassword(Password)
        .Build();

    public Uri BrokerUri => new($"rabbitmq://{_container.Hostname}:{_container.GetMappedPublicPort(5672)}/");

    public Task InitializeAsync() => _container.StartAsync();
    public async Task DisposeAsync() => await _container.DisposeAsync();
}