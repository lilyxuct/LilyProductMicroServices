using System;
using System.Collections.Generic;
using System.Text;

namespace Product.Contracts.Events
{
    public record OrderDeleted(
        Guid Id
    );
}
