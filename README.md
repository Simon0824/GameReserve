
# GameReserve

**GameReserve is an advanced .NET 10 backend application for managing a game catalogue, user accounts, reservations and payments.**

Built using a **Modular Monolith architecture**, the project focuses on Domain-Driven Design, event-driven communication, reliable asynchronous processing and payment integration.

The system goes beyond basic CRUD operations by implementing reservation workflows, payment processing, transactional messaging patterns and distributed caching.

---

## Features

- **Transactional Outbox Pattern** – Reliable domain event publishing to RabbitMQ with database-level locking and lease-based message claiming.
  
- **Multi-Instance Message Processing** – Pessimistic locking with FOR UPDATE SKIP LOCKED allows multiple application instances to process messages safely.
  
- **EF Core Interceptors** – Centralized handling of database operations through EF Core interceptors, including automatic domain event collection and persistence.
  
- **Transactional Request Handling** – Database transactions managed through MediatR pipeline behaviors, ensuring consistent execution of application commands.
  
- **Stripe Webhook Handling** – Securely process asynchronous payment notifications and update reservation statuses.
  
- **Authentication & Authorization** – ASP.NET Core Identity with JWT access and refresh tokens and role-based access control.
  
- **Automated Testing** – Unit and integration tests using xUnit, NSubstitute and Testcontainers.
  
- **Currency Exchange Rates** – Retrieve currency exchange rates from the NBP API with Redis caching.

---

## Architecture diagrams

**High-Level Architecture**

GameReserve is built as a Modular Monolith, consisting of four business modules: Games, Identity, Reservations and Payments. The application uses PostgreSQL for persistence, Redis for caching and RabbitMQ for asynchronous communication between modules.


<p align="center">
<img src="assets/Diagrams/HighLevelArchitecture.png"/>
</p>

**Stripe Payment Processing Flow**

End-to-end payment workflow, including asynchronous communication between modules, RabbitMQ messaging, Inbox processing, Stripe integration and webhook-based payment confirmation.


<p align="center">
<img src="assets/Diagrams/StripePaymentFlow.png"/>
</p>

**Transactional Outbox Pattern**

Domain events are persisted alongside business data within a single database transaction and subsequently published to RabbitMQ by a background processor.

To prevent race conditions when running multiple server instances, Outbox and Inbox message processing uses database-level locking and a lease-based mechanism. Messages are atomically claimed using SQL queries with `FOR UPDATE SKIP LOCKED`, ensuring that each message is processed by only one instance at a time.

<p align="center">
<img src="assets/Diagrams/OutboxPattern.png"/>
</p>


---

## Running the application

1. Clone the repository:

```bash
git clone https://github.com/Simon0824/GameReserve.git
cd GameReserve
```

2. Create your environment configuration:

```bash
cp .env.example .env
```

3. Start the application:

```bash
docker compose up --build
```

Docker Compose starts:

- GameReserve Web API
- PostgreSQL
- Redis
- RabbitMQ


---

## Fake Payment Gateway

The default development configuration uses:

```json
{
  "Payment": {
    "Provider": "Fake"
  }
}
```

The Fake Payment Gateway uses an internal payment processor to simulate payment processing.

This makes it possible to test the complete reservation lifecycle without external payment dependencies.


---

## Stripe Integration

The application also supports Stripe through the official Stripe .NET SDK.

To enable Stripe:

1. Create a Stripe account and obtain your test API key.
2. Configure the following environment variables:

```env
STRIPE_APIKEY=sk_test_your_key
WEBHOOK_KEY=whsec_your_webhook_secret
```

3. Change the payment provider in `compose.yaml`:

```yaml
Payment__Provider: Stripe
```

4. Configure Stripe to send webhook events to:

```text
http://localhost:5110/webhook/stripe
```

For local development, Stripe CLI can forward webhook events:

```bash
stripe listen --forward-to localhost:5110/webhook/stripe
```


---

## Tech Stack

- **Backend:** C#, .NET 10, ASP.NET Core Web API, EF Core, Dapper
  
- **Architecture:** Modular Monolith, DDD, Clean Architecture, CQRS, MediatR
  
- **Messaging:** RabbitMQ, MassTransit, Transactional Outbox/Inbox
  
- **Database & Caching:** PostgreSQL, Redis
  
- **Authentication:** ASP.NET Core Identity, JWT
  
- **Payments:** Stripe API, Webhooks
  
- **Validation:** FluentValidation, MediatR Pipeline Behaviors
  
- **Testing:** xUnit, NSubstitute, FluentAssertions, Testcontainers
  
- **Infrastructure:** Docker, Docker Compose, GitHub Actions, Azure
  
- **External APIs:** NBP Exchange Rates API


---

## Currency Conversion – National Bank of Poland (NBP) API

The application integrates with the public **National Bank of Poland (NBP) Web API** to retrieve foreign exchange rates and convert payment amounts between currencies.

- Uses the NBP Table A API to retrieve average exchange rates.
- Fetches rates for a selected currency using its ISO 4217 currency code.
- Requests exchange-rate data in JSON format over HTTPS.
- Uses the retrieved rate to calculate the converted payment amount in PLN.

**Example API endpoint:**

`https://api.nbp.pl/api/exchangerates/rates/a/usd/?format=json`

This integration demonstrates communication with an external public REST API, handling JSON responses, and incorporating third-party exchange-rate data into the payment workflow.

API documentation: [NBP Web API](https://api.nbp.pl/en.html)


---

## Current Status

**Current stage: Advanced development / hardening.**

The main application architecture and business workflows have been implemented.

Current development focuses on improving reliability, observability and test coverage.

### Implemented

- [x] Modular Monolith architecture
- [x] Four independent business modules
- [x] Rich Domain Model and DDD
- [x] CQRS and MediatR pipeline behaviors
- [x] FluentValidation integration
- [x] JWT authentication and refresh tokens
- [x] User banning and token revocation
- [x] Redis distributed caching
- [x] Reservation and payment workflows
- [x] Fake Payment Gateway
- [x] Stripe integration and webhooks
- [x] RabbitMQ integration
- [x] Transactional Outbox and Inbox patterns
- [x] Background message processing and retention
- [x] PostgreSQL concurrency protection
- [x] Pagination
- [x] Rate limiting
- [x] Health checks
- [x] Docker Compose
- [x] GitHub Actions CI
- [x] Unit and integration test projects

### Planned

- [ ] Dead Letter Queue (DLQ) handling
- [ ] Additional messaging and failure-scenario tests
- [ ] Structured logging with Serilog
- [ ] Distributed tracing and metrics with OpenTelemetry
- [ ] Expanded monitoring and observability
