using MassTransit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Product.API.Data;
using Product.API.Models;
using Product.Contracts.Events;
using Microsoft.EntityFrameworkCore;

namespace Product.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController(AppDbContext dbContext, IPublishEndpoint publishEndpoint) : ControllerBase
    {
        [HttpPost]
        public async Task<IActionResult> CreateProduct([FromBody] ProductModel product)
        {
            product.Id = Guid.NewGuid();
            dbContext.Products.Add(product);

            // Publish the ProductCreated event
            await publishEndpoint.Publish(new ProductCreated(
                product.Id,
                product.Name,
                product.Description ?? string.Empty,
                product.Price
            ));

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

            await publishEndpoint.Publish(new ProductDeleted(id));

            await dbContext.SaveChangesAsync();

            return NoContent();
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] ProductModel updatedProduct,[FromHeader(Name = "X-Message-Id")] Guid? messageId = null)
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

            //await publishEndpoint.Publish(new ProductUpdated(
            //    product.Id,
            //    product.Name,
            //    product.Description ?? string.Empty,
            //    product.Price
            //));

            var evt = new ProductUpdated(product.Id, product.Name, product.Description ?? string.Empty, product.Price);

            if (messageId.HasValue)
                await publishEndpoint.Publish(evt, ctx => ctx.MessageId = messageId.Value);
            else
                await publishEndpoint.Publish(evt);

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
