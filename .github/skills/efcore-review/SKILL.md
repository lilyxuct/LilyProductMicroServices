
---
name: efcore-review
description: Review Entity Framework Core code for query performance, concurrency, data integrity, and database best practices.
---

# Entity Framework Core Review

## Review checklist

### Query Performance
- Detect N+1 query problems.
- Recommend AsNoTracking for read-only queries.
- Prefer projection when full entities are unnecessary.
- Review Include and AsSplitQuery usage.
- Detect premature ToList or ToArray calls.
- Check pagination for large result sets.
- Identify potential missing indexes.
- Review compiled queries for frequently executed queries.

### DbContext Management
- Verify appropriate DbContext lifetimes.
- Detect concurrent operations on the same DbContext.
- Recommend IDbContextFactory when appropriate.
- Check disposal of manually created DbContext instances.

### Data Integrity
- Review transaction boundaries.
- Check optimistic concurrency and RowVersion.
- Review DbUpdateConcurrencyException handling.
- Verify unique constraints where required.
- Check cascade delete behavior.

### Database Operations
- Detect SaveChanges inside unnecessary loops.
- Review batch update and delete opportunities.
- Check parameterization of raw SQL.
- Review database migration safety.
- Check connection pool usage.
- Verify CancellationToken propagation.

## Review output

For each finding, provide:
- Severity.
- File and line number.
- Database or performance impact.
- Recommended improvement.
- Before and after code examples when useful.

Do not assume indexes are missing without schema evidence.
Do not modify files unless explicitly requested.
