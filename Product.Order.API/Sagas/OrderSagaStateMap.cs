using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Product.Order.API.Sagas
{
    public class OrderSagaStateMap : SagaClassMap<OrderSagaState>
    {
        protected override void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<OrderSagaState> entity, ModelBuilder model)
        {
            entity.ToTable("OrderSagaStates");
            entity.HasKey(x => x.CorrelationId);

            entity.Property(x => x.CurrentState).HasMaxLength(64);
            entity.Property(x => x.FailureReason).HasMaxLength(256);

            entity.HasIndex(x => x.OrderId).IsUnique();
        }
    }
}