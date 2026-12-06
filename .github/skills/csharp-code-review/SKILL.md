
---
name: csharp-code-review
description: Review C# and .NET code for correctness, performance, maintainability, concurrency, and security.
---

# C# Code Review

## Review checklist

### Async and Await
- Detect unnecessary Task.Run for I/O-bound operations.
- Avoid blocking async calls with .Result or .Wait().
- Check CancellationToken propagation.
- Identify unobserved tasks and async void methods.
- Check for excessive concurrency in Task.WhenAll.

### Thread Safety
- Identify race conditions and shared mutable state.
- Check lock, SemaphoreSlim, and Interlocked usage.
- Verify atomic operations on concurrent collections.
- Detect potential deadlocks and thread pool starvation.

### Dependency Injection
- Verify Singleton, Scoped, and Transient lifetimes.
- Detect captive dependencies.
- Check IDisposable resource management.

### Code Quality
- Apply SOLID principles where appropriate.
- Identify duplicated and unnecessarily complex code.
- Check naming conventions and nullable reference types.
- Avoid unnecessary allocations and multiple enumeration.

### Exception Handling
- Avoid silently swallowing exceptions.
- Preserve original stack traces.
- Check structured logging.
- Prevent sensitive information from appearing in logs.

## Review output

For each finding, provide:
- Severity: Critical, High, Medium, or Low.
- File name and line number.
- Explanation of the problem.
- Recommended fix.
- Corrected code example when appropriate.

Do not modify files unless explicitly requested.
Do not report speculative issues as confirmed defects.
