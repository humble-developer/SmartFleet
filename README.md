# SmartFleet - Microservices scaffold (.NET 8)

This repository is a **scaffold** Visual Studio solution for the *SmartFleet* fleet-management microservices platform described in your problem statement. It contains the following projects:

- `Common` - shared helpers (idempotency store).
- `Auth` - JWT auth token issuer (demo).
- `Vehicle` - Vehicle metadata service (REST, EF Core + PostgreSQL).
- `Driver` - Driver profile service (REST, EF Core + PostgreSQL).
- `Trip` - Trip service (CQRS: write DB + read DB projection).
- `Telemetry` - gRPC service that supports streaming telemetry data.
- `Notification` - Notification API (email/SMS endpoints).

## What's included
- Minimal API code (Program.cs) for each service.
- `.csproj` files targeting .NET 8.
- `telemetry.proto` for gRPC service.
- `docker-compose.yml` to run a local Postgres + services (build images).
- Basic Serilog integration and OpenTelemetry hooks in Telemetry service.
- Simple idempotency example via `Idempotency-Key` header.

## How to open
1. Download and unzip `SmartFleetSolution.zip`.
2. Open `SmartFleet.sln` in Visual Studio 2022/2023 (with .NET 8 SDK installed).
3. Run `dotnet restore` and build.

## Run locally (recommended)
- Ensure you have Docker and .NET 8 SDK installed.
- From repository root:
```bash
docker compose up --build
```
This launches Postgres and builds the services. The services are minimal and may require manual creation of read/write tables for Trip read-projection.

## Notes & Next steps (you should implement)
- Replace demo JWT signing key with a secure key or use IdentityServer/ASP.NET Identity.
- Add migrations / EF Core migrations for each DbContext and run them against Postgres.
- Implement production-grade idempotency (persistent store, distributed locks).
- Add health checks, more observability (traces with exporters), distributed correlation IDs.
- Add Kubernetes manifests (a starter `k8s/` folder is included).
- Add full logging enrichment (service name, environment).
- Hook Notification service to real providers (SendGrid/Twilio).
- Secure internal gRPC with mTLS or JWT per call.

This scaffold aims to save time — use it as a starting point and iterate toward production.

