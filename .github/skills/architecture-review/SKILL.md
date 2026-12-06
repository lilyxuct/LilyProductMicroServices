
---
name: architecture-review
description: Review .NET solution architecture, project dependencies, design patterns, and maintainability.
---

# Architecture Review

## Review checklist

### Clean Architecture
- Verify separation of concerns.
- Check dependency direction between layers.
- Detect circular project dependencies.
- Prevent domain logic from depending on infrastructure.
- Keep business logic out of controllers.

### Design Principles
- Review SOLID principles.
- Identify tightly coupled components.
- Detect unnecessary abstractions.
- Prefer composition over inheritance when appropriate.
- Avoid overengineering.

### API Design
- Review REST API conventions.
- Verify appropriate HTTP status codes.
- Check request validation.
- Review API versioning and backward compatibility.
- Check authentication and authorization.
- Verify consistent error responses.

### Design Patterns
- Evaluate Repository and Unit of Work usage.
- Review CQRS implementation when applicable.
- Check whether design patterns solve actual problems.
- Identify unnecessary architectural complexity.

### Testability
- Verify that business logic can be tested independently.
- Identify tightly coupled external dependencies.
- Check unit and integration test coverage.

## Review output

For each finding, provide:
- Severity.
- Affected project and file.
- Architectural concern.
- Business or technical impact.
- Recommended improvement.
- Implementation example when useful.

Respect existing architectural decisions.
Do not introduce patterns without a clear benefit.
Do not modify files unless explicitly requested.
