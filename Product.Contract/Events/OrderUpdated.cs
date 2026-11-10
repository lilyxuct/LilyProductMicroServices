using System;
using System.Collections.Generic;
using System.Text;

namespace Product.Contracts.Events
{
    public record OrderUpdated(
         Guid Id,
         Guid ProductId,
         int Quantity,
         decimal UnitPrice,
         string Status
     );
}
