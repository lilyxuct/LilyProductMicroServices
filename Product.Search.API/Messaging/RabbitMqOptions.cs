using System;
using System.Collections.Generic;
using System.Text;

namespace Product.Search.API.Messaging
{
    public class RabbitMqOptions
    {
        public string Host { get; set; } = "localhost";
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
    }
}

