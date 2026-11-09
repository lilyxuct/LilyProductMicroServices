using System;
using System.Threading.Tasks;
using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Product.Search.API.Data;

namespace Product.Search.API.Messaging
{
    // Generic consume filter that records MessageId into the ConsumedMessages table
    // before the consumer executes. If the insert fails due to a duplicate (unique PK),
    // the message is treated as a duplicate and skipped.
    public class IdempotencyFilter<T> : IFilter<ConsumeContext<T>> where T : class
    {
        readonly ILogger<IdempotencyFilter<T>> _logger;
        readonly ConsumerDbContext _db;

        public IdempotencyFilter(ILogger<IdempotencyFilter<T>> logger, ConsumerDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        public void Probe(ProbeContext context)
        {
            context.CreateScope("idempotency-filter");
        }

        public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
        {
            var messageId = context.MessageId;

            if (!messageId.HasValue)
            {
                _logger.LogWarning("MessageId missing on incoming message of type {MessageType}; dedupe cannot be guaranteed.", typeof(T).Name);
                await next.Send(context).ConfigureAwait(false);
                return;
            }

            var envelopeId = messageId.Value;

            var consumed = new ConsumedMessage
            {
                MessageId = envelopeId,
                CreatedAt = DateTime.UtcNow,
                MessageType = typeof(T).Name
            };

            _db.ConsumedMessages.Add(consumed);

            // Retry loop for transient SQLite busy errors.
            const int maxAttempts = 4;
            var attempt = 0;
            var baseDelayMs = 100;

            while (true)
            {
                attempt++;
                try
                {
                    await _db.SaveChangesAsync(context.CancellationToken).ConfigureAwait(false);
                    _logger.LogDebug("Idempotency record inserted for MessageId={MessageId}", envelopeId);
                    break;
                }
                catch (DbUpdateException dbEx)
                {
                    // Inspect inner exception for SQLite-specific error codes.
                    var sqliteEx = dbEx.InnerException as Microsoft.Data.Sqlite.SqliteException;
                    if (sqliteEx != null)
                    {
                        // SQLITE_CONSTRAINT (19) -> duplicate key (already processed)
                        if (sqliteEx.SqliteErrorCode == 19)
                        {
                            _logger.LogInformation(dbEx, "Duplicate message detected in idempotency filter for MessageId={MessageId} - skipping consumer.", envelopeId);
                            return;
                        }

                        // SQLITE_BUSY (5) -> transient lock contention, retry
                        if (sqliteEx.SqliteErrorCode == 5 && attempt < maxAttempts)
                        {
                            var delay = baseDelayMs * (1 << (attempt - 1)); // exponential backoff
                            _logger.LogWarning(dbEx, "SQLite busy when inserting idempotency record (attempt {Attempt}/{Max}). Retrying after {Delay}ms.", attempt, maxAttempts, delay);
                            try
                            {
                                await Task.Delay(delay, context.CancellationToken).ConfigureAwait(false);
                            }
                            catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
                            {
                                throw;
                            }
                            continue;
                        }
                    }

                    // If we get here, it's not a handled sqlite duplicate or retryable busy - treat as duplicate for other constraint-like errors, otherwise rethrow.
                    // For safety, if no sqlite exception present, assume non-duplicate and rethrow so retry policies can handle it.
                    if (sqliteEx == null)
                    {
                        _logger.LogError(dbEx, "Unexpected DB update error writing idempotency record for MessageId={MessageId}", envelopeId);
                        throw;
                    }

                    _logger.LogError(dbEx, "Non-retryable sqlite error when writing idempotency record for MessageId={MessageId}", envelopeId);
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error when writing idempotency record for MessageId={MessageId}", envelopeId);
                    throw;
                }
            }

            await next.Send(context).ConfigureAwait(false);
        }
    }
}
