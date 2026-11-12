using Asp.Versioning;
using MassTransit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Polly.CircuitBreaker;
using Product.API.Data;
using Product.API.Models;
using Product.API.Services;
using Product.Contracts.Events;

namespace Product.API.Controllers
{
    [ApiController]
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class ProductsController(AppDbContext dbContext, IMessagePublisher messagePublisher) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromBody] ProductModel product)
        {
            product.Id = Guid.NewGuid();
            dbContext.Products.Add(product);

            // Publish the ProductCreated event via IMessagePublisher (circuit-protected)
            try
            {
                await messagePublisher.PublishAsync(new ProductCreated(
                    product.Id,
                    product.Name,
                    product.Description ?? string.Empty,
                    product.Price
                ));
            }
            catch (BrokenCircuitException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Message broker unavailable (circuit open).");
            }

            await dbContext.SaveChangesAsync();

            return Ok(product);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(Guid id)
        {
            var product = await dbContext.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            dbContext.Products.Remove(product);

            try
            {
                await messagePublisher.PublishAsync(new ProductDeleted(id));
            }
            catch (BrokenCircuitException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Message broker unavailable (circuit open).");
            }

            await dbContext.SaveChangesAsync();

            return NoContent();
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] ProductModel updatedProduct, [FromHeader(Name = "X-Message-Id")] Guid? messageId = null)
        {
            var product = await dbContext.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            product.Id = id;
            product.Name = updatedProduct.Name;
            product.Description = updatedProduct.Description ?? string.Empty;
            product.Price = updatedProduct.Price;

            var evt = new ProductUpdated(product.Id, product.Name, product.Description ?? string.Empty, product.Price);

            try
            {
                if (messageId.HasValue)
                    await messagePublisher.PublishAsync(evt, messageId.Value);
                else
                    await messagePublisher.PublishAsync(evt);
            }
            catch (BrokenCircuitException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Message broker unavailable (circuit open).");
            }

            await dbContext.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet]
        public async Task<IActionResult> GetProducts()
        {
            var products = await dbContext.Products.AsNoTracking().ToListAsync();
            return Ok(products);
        }
    }
}