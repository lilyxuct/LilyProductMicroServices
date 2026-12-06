
# GitHub Copilot Instructions

## General Guidelines

- Follow existing project conventions and architecture.
- Write clean, maintainable, and testable C# code.
- Follow SOLID, DRY, and KISS principles.
- Avoid unnecessary complexity and overengineering.
- Prefer built-in .NET functionality over unnecessary dependencies.
- Do not introduce breaking changes without explaining the impact.
- Use features supported by the project's target .NET version.

## C# Coding Standards

- Use meaningful names for classes, methods, and variables.
- Enable and respect nullable reference types.
- Prefer strongly typed models over dynamic objects.
- Use async/await for I/O-bound operations.
- Avoid blocking asynchronous operations with .Result or .Wait().
- Propagate CancellationToken where appropriate.
- Dispose unmanaged resources properly.
- Avoid unnecessary memory allocations.
- Ensure thread safety when accessing shared mutable state.

## Architecture

- Follow the existing architectural boundaries.
- Keep controllers thin.
- Place business logic in the appropriate application or domain layer.
- Use dependency injection.
- Respect Singleton, Scoped, and Transient lifetimes.
- Avoid circular dependencies.
- Use DTOs for external API contracts.
- Do not expose database entities directly through APIs.
- Introduce design patterns only when justified.

## Web API

- Follow REST API conventions.
- Use appropriate HTTP status codes.
- Validate incoming requests.
- Use consistent error responses with ProblemDetails where supported.
- Use centralized exception handling.
- Implement authentication and authorization appropriately.
- Support API versioning when required.
- Use IHttpClientFactory for outbound HTTP calls.

## Entity Framework Core

- Use asynchronous database operations where appropriate.
- Use AsNoTracking for read-only queries when tracking is unnecessary.
- Avoid N+1 query problems.
- Prefer projection when full entities are unnecessary.
- Use pagination for large datasets.
- Do not share DbContext across concurrent operations.
- Use IDbContextFactory when independent contexts are required.
- Use optimistic concurrency when appropriate.
- Maintain appropriate transaction boundaries.
- Parameterize raw SQL queries.

## Microservices

- Maintain clear service boundaries.
- Respect independent database ownership.
- Minimize unnecessary synchronous service dependencies.
- Use appropriate timeouts for external calls.
- Apply retry with exponential backoff for transient failures.
- Retry only operations that are safe to retry.
- Use circuit breakers where appropriate.
- Ensure message consumers are idempotent.
- Use transactional outbox and inbox patterns when required.
- Use Saga patterns for distributed workflows when justified.
- Handle dead-letter messages appropriately.
- Maintain backward compatibility for event contracts.

## Security

- Never hardcode passwords, API keys, or connection secrets.
- Use environment variables or secure secret management.
- Validate and sanitize external input where appropriate.
- Prevent SQL injection.
- Apply least-privilege authorization.
- Do not expose sensitive information in logs or API responses.
- Avoid returning internal exception details to clients.

## Logging and Observability

- Use ILogger and structured logging.
- Include correlation IDs where appropriate.
- Support distributed tracing across services.
- Use appropriate logging levels.
- Implement meaningful health checks.
- Avoid silently swallowing exceptions.
- Preserve original exception stack traces.

## Testing

- Follow the existing testing framework and conventions.
- Use Arrange, Act, Assert.
- Test successful and failure scenarios.
- Test important edge cases.
- Include integration tests for critical workflows.
- Test message consumer idempotency.
- Test concurrency and resilience where relevant.
- Do not modify tests merely to hide implementation defects.

## Code Review

- Prioritize correctness, security, and data integrity.
- Identify concurrency and performance issues.
- Check for architectural violations.
- Identify missing or inadequate tests.
- Review backward compatibility.
- Report actionable findings with file names and line numbers.
- Explain the impact and recommend a fix.
- Avoid reporting speculative issues as confirmed defects.
- Use specialized review skills when available.

## Code Modification

- Make focused changes related to the requested task.
- Avoid unrelated refactoring.
- Preserve existing functionality.
- Explain significant architectural changes.
- Build and run relevant tests when possible.
- Report any failed checks or tests that could not be executed.
- Do not modify files during a review-only request.
