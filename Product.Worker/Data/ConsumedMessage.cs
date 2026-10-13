using System;

namespace Product.Worker.Data
{
    public class ConsumedMessage
    {
        public Guid MessageId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? MessageType { get; set; }
    }
}