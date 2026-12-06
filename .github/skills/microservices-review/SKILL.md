
---
name: microservices-review
description: Review .NET microservices for distributed system reliability, messaging, resilience, security, and observability.
---

# Microservices Review

## Review checklist

### Service Boundaries
- Verify independent service responsibilities.
- Review database ownership.
- Detect excessive synchronous service dependencies.
- Check API and event contract compatibility.

### Resilience
- Verify appropriate timeouts.
- Review retry policies and exponential backoff.
- Check circuit breaker implementation.
- Review bulkhead isolation.
- Prevent retry storms.
- Verify retries are safe for the operation.

### Messaging
- Review RabbitMQ, MassTransit, and Azure Service Bus usage.
- Check message acknowledgment and completion.
- Verify consumer idempotency.
- Review dead-letter queue handling.
- Check duplicate message processing.
- Review message ordering requirements.

### Distributed Transactions
- Review transactional outbox implementation.
- Check inbox and deduplication mechanisms.
- Review Saga orchestration or choreography.
- Verify compensating transactions.
- Check eventual consistency handling.

### API Gateway
- Review YARP or API Management configuration.
- Check rate limiting.
- Verify authentication and authorization.
- Review request routing and timeout policies.

### Observability
- Check structured logging.
- Verify correlation IDs and distributed tracing.
- Review health checks.
- Check error rates and P95/P99 latency metrics.

### Deployment
- Review Docker configuration.
- Check environment-specific settings.
- Detect hardcoded credentials.
- Review graceful shutdown.
- Check readiness and liveness probes where applicable.

## Review output

For each finding, provide:
- Severity.
- Affected service, file, and line number.
- Potential failure scenario.
- Production impact.
- Recommended fix.
- Implementation example when useful.

Do not recommend distributed system patterns unless
the application requires them.
Do not modify files unless explicitly requested.
