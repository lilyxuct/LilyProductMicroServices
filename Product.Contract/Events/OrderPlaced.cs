using System;
using System.Collections.Generic;
using System.Text;

namespace Product.Contracts.Events
{
    public record OrderPlaced(
        Guid Id,
        Guid ProductId,
        int Quantity,
        decimal UnitPrice,
        string Status
    );
}
