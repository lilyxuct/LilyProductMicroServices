using System;
using System.Collections.Generic;
using System.Text;

namespace Product.Contracts.Events
{
    public record ProductCreated
    (
            Guid Id,
            string Name,   
            string Description,
            decimal Price
    );
}
