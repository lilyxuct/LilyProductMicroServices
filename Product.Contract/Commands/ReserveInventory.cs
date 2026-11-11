using System;
using System.Collections.Generic;
using System.Text;

namespace Product.Contracts.Commands
{
    public record ReserveInventory(Guid OrderId, Guid ProductId, int Quantity);
}
