using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Polly.CircuitBreaker;
using Product.Order.API.Data;
using Product.Contracts.Events;
using Product.Order.API.Models;
using Product.Order.API.Services;

namespace Product.Order.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController(OrderDbContext dbContext, IMessagePublisher messagePublisher) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] OrderModel order, [FromHeader(Name = "X-Message-Id")] Guid? messageId = null)
        {
            order.Id = Guid.NewGuid();
            order.Status = "Placed";
            order.UpdatedAtUtc = DateTime.UtcNow;

            dbContext.Orders.Add(order);

            var evt = new OrderPlaced(order.Id, order.ProductId, order.Quantity, order.UnitPrice, order.Status);

            try
            {
                if (messageId.HasValue) await messagePublisher.PublishAsync(evt, messageId.Value);
                else await messagePublisher.PublishAsync(evt);
            }
            catch (BrokenCircuitException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Message broker unavailable (circuit open).");
            }

            await dbContext.SaveChangesAsync();
            return Ok(order);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateOrder(Guid id, [FromBody] OrderModel updated, [FromHeader(Name = "X-Message-Id")] Guid? messageId = null)
        {
            var order = await dbContext.Orders.FindAsync(id);
            if (order is null) return NotFound();

            order.ProductId = updated.ProductId;
            order.Quantity = updated.Quantity;
            order.UnitPrice = updated.UnitPrice;
            order.Status = updated.Status;
            order.UpdatedAtUtc = DateTime.UtcNow;

            var evt = new OrderUpdated(order.Id, order.ProductId, order.Quantity, order.UnitPrice, order.Status);

            try
            {
                if (messageId.HasValue) await messagePublisher.PublishAsync(evt, messageId.Value);
                else await messagePublisher.PublishAsync(evt);
            }
            catch (BrokenCircuitException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Message broker unavailable (circuit open).");
            }

            await dbContext.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteOrder(Guid id)
        {
            var order = await dbContext.Orders.FindAsync(id);
            if (order is null) return NotFound();

            dbContext.Orders.Remove(order);

            try
            {
                await messagePublisher.PublishAsync(new OrderDeleted(id));
            }
            catch (BrokenCircuitException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Message broker unavailable (circuit open).");
            }

            await dbContext.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders()
        {
            var orders = await dbContext.Orders.AsNoTracking().ToListAsync();
            return Ok(orders);
        }
    }
}