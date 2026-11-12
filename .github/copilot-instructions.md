# Copilot Instructions

## Project Guidelines
- Prioritize implementing business functionality (product search, order service, AI prompt flow) before migrating transport from RabbitMQ to Azure Service Bus; treat Service Bus migration as a later step.
- Ensure that answers reference the intended project precisely; correct the assistant when it targets the wrong API.
- Keep saga tests in an independent test project rather than mixing them with idempotency tests.
- Maintain a clean architecture by adding a new microservice and using only synchronous REST API calls for that flow, avoiding hybrid broker+REST patterns.
- Provide implementation examples that focus only on directly related controller methods without requiring complete boilerplate for every method.