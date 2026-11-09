using System;
using System.Collections.Concurrent;

namespace Product.Search.API.Services
{
    public interface IProcessedMessageTracker
    {
        /// <summary>
        /// Returns true if this messageId was newly marked as processed; false if it was already processed.
        /// </summary>
        bool TryMarkProcessed(Guid messageId);
    }

    public class InMemoryProcessedMessageTracker : IProcessedMessageTracker
    {
        private readonly ConcurrentDictionary<Guid, byte> _seen = new();

        public bool TryMarkProcessed(Guid messageId) => _seen.TryAdd(messageId, 0);
    }
}
