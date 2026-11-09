using System;

namespace Product.Search.API.Data
{
    public class ConsumedMessage
    {
        public Guid MessageId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? MessageType { get; set; }
    }
}