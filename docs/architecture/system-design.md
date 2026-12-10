> **Tài liệu V3 lịch sử: chính sách demo mới 07/12/2026 ưu tiên.** Xem [DEMO-FIRST](../integration/DEMO-FIRST.md) và [rào RAM 16 GB](../integration/RESOURCE-LIMITS-16GB.md). Production/upgrade/security/full-test gates không bắt buộc cho local demo. Không chạy cả solution/CI matrix trên máy chủ dự án; chỉ reset DB demo local đã xác minh. Nội dung lịch sử giữ làm evidence/reference.

# System design — Clean Layered Architecture

```mermaid
flowchart TD
 React[React SPA] -->|same-origin HTTP JSON| Api[ASP.NET Core 10 API]
 Api --> App[Application use cases and ports]
 App --> Domain[Rich Domain Model]
 Infra[Infrastructure] --> App
 Infra --> Domain
 Api -. composition root .-> Infra
 Infra --> Sql[(SQL Server)]
 Infra -. later .-> Media[Object storage and AI]
```
Compile-time references inward; Domain no dependencies. API Infrastructure reference composition only (DI/local bootstrap); Application owns ports, trusted Actor, orchestration, commit. Infrastructure EF DbContext, mappings, repository, Identity adapter. Query projection where possible; starter catalog projects, authoring queue rehydrates bounded set for simplicity. No generic repo, no service layer duplicating Domain. One DB/host, feature boundaries by folders; not independently deployable modules. CQRS logic only, direct use case service; no MediatR or event sourcing. Rich aggregate state changes explicit. Use domain services only where needed, TimeProvider at boundary, no hidden IO/time in domain. Cross-aggregate invariants via transaction/constraints.

## Runtime baseline
Development: API localhost:5080, Vite localhost:5173 with proxy `/api` and `/health`, SQL Server localhost:1433. No wildcard CORS. API appsettings contains placeholder local connection; env for real secrets. Health live checks process only, not DB. OpenAPI local. Startup rejects non-Development until security gate. Docker Compose starts DB only. Deployment target reverse proxy single HTTPS origin, static React build served separately or API static files via approved ADR; no production config bundled.

## Security
ASP.NET Core Identity Guid key, cookie HttpOnly/SameSite Lax, Secure in non-local design, CSRF token GET + header on unsafe requests, credential rate limit and lockout. Role claims fetched on each authorized application request, whitelist code. Endpoint requires auth; application validates specific permission/owner; domain validates state/self-review. No bearer token in localStorage. No direct account self-promotion. Local register does not verify email; generic error, no recovery. Admin MFA and revocation planned. Do not expose dev API/network or use real credentials.

## Persistence and consistency
EF Core SQL Server, private collection mapping; application revision concurrency checked client and DB. SaveChanges atomic for content aggregate; no automatic startup migrations. Design factory env connection string. Unique course/number and lesson position. Concurrent duplicate child insert may produce provider constraint error; target map known constraint conflicts to 409 and test real provider. Version/snapshot/history and idempotency as domain specs. Migrations reviewed/generated with tool, never fabricated. No destructive reset production.

## External services future
Approved audio TTS and media storage require verified rights, resource scope and upload scanning as applicable. AI is future architecture beyond M0–M7. Provider, SDK, endpoints, migration, workers, UI and runtime consent require separate approval. Fixed-answer grading remains deterministic. Background jobs and an outbox require a durable consumer. [P-12](database/policies-rollout.md#54-ai--deferred-architecture-only-approved)

## References
- https://learn.microsoft.com/ef/core/providers/sql-server/
- https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0
- https://learn.microsoft.com/en-us/aspnet/core/security/authorization/policies?view=aspnetcore-10.0
- https://learn.microsoft.com/en-us/ef/core/saving/concurrency
