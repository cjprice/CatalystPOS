AI-Assisted Shop Management System (Blazor Server, SQLite, Cognito, Bedrock)
Architecture
Blazor Server on ASP.NET Core (SignalR real-time; cookie auth via OIDC to AWS Cognito).
Single-tenant: one container per shop. SQLite DB file volume-mounted; WAL enabled; nightly backup job.
APIs hosted in same app with distinct prefixes:
Private API: /api/private/* — JWT Bearer (Cognito) for staff/mobile.
Public API: /api/public/* — Partner Key + Tenant API Key (HMAC) and rate limits.
AI via AWS Bedrock (Claude family) with server-side orchestration.
Containerized build (multi-stage), health checks, and persistent volume for app_data/app.db.
Solution layout (use the existing solution in this folder)
Use the current Blazor Server project as the web host; no new projects.
Add folders in the web project:
Pages/, Components/
Api/Public/ (public endpoints), Api/Private/ (private endpoints)
AI/ (Bedrock client, prompts, orchestration)
Data/ (EF Core DbContext, entities, migrations, seed)
Auth/ (Cognito config, API‑key middleware, policies)
appsettings.json with SQLite path, Cognito, Bedrock settings
deploy/ for Dockerfile and docker-compose.shop.yml
docs/ for public-api.md and private-api.md
Data model (SQLite via EF Core)
Customers: Id, FirstName, LastName, Email, Phone, Address fields, CreatedAt
Vehicles: Id, Vin, Year, Make, Model, Trim, Mileage, Plate, CustomerId (FK)
RepairOrders: Id, Number, Status, CustomerId, VehicleId, AdvisorId, OpenedAt, ClosedAt, Notes
ROItems: Id, ROId (FK), Type (Labor/Part/Fee), Code, Description, Qty, UnitPrice, Discount
Estimates: Id, ROId (FK), Title, Status, Total
Users (local table for roles mapping): Id, CognitoSub, Email, Role (Owner/Advisor/Tech)
Partners: Id, Name, KeyId, SecretHash, Status
ApiKeys: Id, TenantKeyId, SecretHash, CreatedByUserId, Scopes, ExpiresAt, RevokedAt
AuditLogs: Id, ActorType, ActorId, Action, Entity, EntityId, Timestamp, MetadataJson

Detailed ERD Schema (16 entities)
The complete entity-relationship diagram includes the following entities with their relationships:

Core Entities:
1. Customers (id PK)
   - Attributes: PosLocationId, PosCustomerId, PosStatus, FirstName, LastName, CompanyName, IsBusiness, SourceOfContact, DateBirth, DateFirstVisit, DateLastVisit, EmailCommunication, CallCommunication, TextCommunication, MailCommunication, DateCreated, DateUpdated, RowStatus, RowVersion
   - Relationships: 1:* with Vehicle, Customer Notes, Appointment, Phone, Email, Address

2. Vehicle (id PK, FK1 CustomerId)
   - Attributes: PosVehicleId, Make, Model, Year, Engine, VinNumber, LicensePlate, GVWRating, LastMileage, FuelType, Category, PosStatus, Type, DateInspection, DateCreated, DateUpdated, RowStatus, RowVersion
   - Relationships: 1:* with Vehicle Notes, Vehicle Recommendations, Order, Appointment

3. Order (id PK, FK1 VehicleId, FK2 LocationId, FK3 EmployeeId)
   - Attributes: PosOrderId, PosOrderNumber, DateOpen, DateClosed, PriceSubtotal, PriceTotal, PriceTax, PriceParts, PriceLabor, HoursLabor, Description, Source, Notes, Type, Category, OrderStatus, VehicleMileage, PosStatus, DateCreated, DateUpdated, RowStatus, RowVersion
   - Relationships: 1:* with Services; optional relationships with Vehicle Recommendations, Appointment

4. Services (id PK, FK1 OrderId, FK2 EmployeeId)
   - Attributes: PosServiceId, Status, DateCreated, AcceptionStatus, DateUpdated, RowStatus, RowVersion
   - Relationships: 1:* with Parts, Labor

5. Parts (id PK, FK1 ServiceId)
   - Attributes: PosPartId, PosPartNumber, AcceptionStatus, Notes, Quantity, Charged, PartListPrice, PartPrice, PartCost, Description, Status, Type, Category, PosStatus, DateCreated, DateUpdated, RowStatus, RowVersion

6. Labor (id PK, FK1 EmployeeId, FK3 ServiceId)
   - Attributes: PosLaborId, DateStart, DateEnd, Rate, TimeActual, TimeCharged, Charged, Description, Details, Notes, Type, Category, Status, AcceptionStatus, PosStatus, DateCreated, DateUpdated, RowStatus, RowVersion

7. Employee (id PK, FK1 LocationId)
   - Attributes: PosEmployeeId, Name, Country, Region, Code, City, Street, PhoneNumber, PhoneIsd, Email, Description, Status, Position, PosStatus, DateCreated, DateUpdated, RowStatus, RowVersion
   - Relationships: 1:* with Services, Labor; optional relationship with Order

8. Appointment (id PK, FK1 CustomerId, FK2 VehicleId, FK3 LocationId, FK4 OrderId)
   - Attributes: PosAppointmentId, Date, Description, Details, Notes, Type, Status, PosStatus, DateCreated, DateUpdated, RowStatus, RowVersion

9. Locations (id PK)
   - Attributes: PosLocationId, Name, DateCreated, AddressStreet, AddressCity, AddressCode, AddressRegion, AddressCountry, AddressLatitude, AddressLongitude, PosStatus, DateUpdated, RowStatus, RowVersion
   - Relationships: 1:* with Vehicle Recommendations, Order, Appointment, Employee

Supporting Entities:
10. Customer Notes (id PK, FK1 CustomerId)
    - Attributes: PosNoteId, NoteText, DateCreated, DateUpdated, RowStatus, RowVersion

11. Vehicle Notes (id PK, FK1 VehicleId)
    - Attributes: PosNoteId, NoteText, DateCreated, DateUpdated, RowStatus, RowVersion

12. Vehicle Recommendations (id PK, FK1 VehicleId, FK2 LocationId, FK3 OrderId)
    - Attributes: PosRecommendationId, DateDue, MileageDue, Text, Details, Notes, Type, RecommendationStatus, PosStatus, DateCreated, DateUpdated, RowStatus, RowVersion

13. Inspections (id PK, FK1 InspectionId)
    - Attributes: DateCreated, AcceptionStatus, DateUpdated, RowStatus, RowVersion

14. Phone (id PK, FK1 CustomerId)
    - Attributes: PosPhoneId, IsPrimary, Label, Description, CallAllowed, TextAllowed, PhoneRaw, PhoneNumber, PhoneIsd, PhoneKind, Status, DateCreated, DateUpdated, RowStatus, RowVersion

15. Email (id PK, FK1 CustomerId)
    - Attributes: PosEmailId, IsPrimary, Label, Description, EmailAllowed, Email, Status, DateCreated, DateUpdated, RowStatus, RowVersion

16. Address (id PK, FK1 CustomerId)
    - Attributes: PosAddressId, IsPrimary, Label, Street, City, Code, Region, Country, Latitude, Longitude, Status, DateCreated, DateUpdated, RowStatus, RowVersion

Key Relationships:
- Customers → Vehicle (1:*)
- Customers → Customer Notes, Phone, Email, Address (1:*)
- Vehicle → Vehicle Notes, Vehicle Recommendations (1:*)
- Vehicle → Order, Appointment (1:*)
- Order → Services (1:*)
- Services → Parts, Labor (1:*)
- Employee → Services, Labor (1:*)
- Locations → Vehicle Recommendations, Order, Appointment, Employee (1:*)
- Order → Vehicle Recommendations, Appointment (optional 1:*)
Security
Cognito OIDC for web login (cookie auth) and JWT Bearer for private API.
Authorization policies: Owner, Advisor, Technician via role claims; map Cognito groups -> app roles.
Public API auth flow (Admin-managed partners):
Headers: X-Partner-KeyId, X-Api-Key, X-Timestamp, X-Signature.
Signature: base64(HMACSHA256(secret, method + path + timestamp + sha256(body))).
Partner keys are provisioned in the central Admin app; POS receives a synced registry of hashed partner key records (pull or webhook) and never creates/rotates partner keys.
Middleware validates freshness (±5 min), existence, status, and signature; attaches PartnerId and TenantId to HttpContext.
Rate limiting: per-Partner and per-ApiKey buckets; 429 with Retry-After.
Secrets: store keys hashed with HMAC + salt; show key once on creation.
APIs (MVP)
Public: POST /api/public/v1/repair-orders (create RO), GET /api/public/v1/repair-orders/{number}; POST /api/public/v1/customers and vehicles; idempotency via Idempotency-Key.
Private: CRUD for Customers, Vehicles, ROs, ROItems; Search; AI suggestion endpoints (/api/private/v1/ai/suggest-estimate, /ai/compose-message).
OpenAPI: two Swagger documents, separate API keys/JWT auth schemes; example requests incl. signature.
Blazor UI (MVP)
RO Board page with swimlanes (New, Estimates, Approved, In Progress, Done) and search/filter.
RO Detail page: customer/vehicle panels, concerns, internal notes, estimates list with AI suggestions.
Customers page: list + create/edit.
Vehicles page: list + create/edit.
Shared components: RoCard, EstimateRow, Tag, KebabMenu, ProgressBar.
AI (Bedrock)
Bedrock client with model selection; prompt templates for:
Triage complaint → service packages
Estimate generation from complaint, vehicle, mileage
Inspection checklist suggestions
Customer-facing message from RO changes
Server-side streaming to SignalR hub for incremental suggestions; deterministic JSON schema outputs.
DevOps & Ops
Dockerfile (multi-stage), health checks (/healthz), readiness (/readyz).
Compose file mounts ./shop_data/app.db → /app/app_data/app.db.
Nightly backup container job compressing DB to S3 (per-tenant bucket).
Serilog + structured logs; basic metrics; log redaction for PII.
Implementation notes (essential)
EF: enable WAL: PRAGMA journal_mode=WAL; on open; set busy timeout.
Migrations: dotnet ef migrations add Init and ... update during container start.
Sample API-key middleware skeleton:
public sealed class ApiKeyAuthMiddleware
{
    private readonly RequestDelegate _next;
    public ApiKeyAuthMiddleware(RequestDelegate next) => _next = next;
    public async Task Invoke(HttpContext ctx, IPartnerKeyValidator validator)
    {
        // Extract headers, validate timestamp/window, compute HMAC, set ctx.Items["PartnerId"], ctx.Items["TenantId"], await _next(ctx);
    }
}
Configuration (minimal examples)
- appsettings.Development.json keys:
  - ConnectionStrings:Default = "Data Source=app_data/app.db"
  - Cognito: Authority, ClientId, MetadataAddress
  - Bedrock: Region, ModelId, MaxTokens, Temperature
  - RateLimiting: PublicApi, PrivateApi (fixed-window params)
  - Logging: Serilog minimum levels and sinks

Program wiring (high level)
- Services:
  - AddDbContext with SQLite and WAL pragmas on open; AddHealthChecks().AddSqlite
  - AddAuthentication: Cookies (OIDC) + JwtBearer (Cognito)
  - AddAuthorization with Owner/Advisor/Technician policies
  - AddRateLimiter with separate policies for public/private APIs
  - AddEndpointsApiExplorer + two Swagger docs (public/private)
  - AddSignalR; AddHttpClient; register Bedrock client and prompt services
- Pipeline:
  - UseForwardedHeaders → UseSerilogRequestLogging → UseRateLimiter
  - UseAuthentication → UseAuthorization
  - MapHub("/hubs/ai") for AI streaming
  - MapGroup("/api/public").RequireRateLimiting("public").Use(ApiKeyAuthMiddleware)
  - MapGroup("/api/private").RequireRateLimiting("private").RequireAuthorization("Staff")
  - MapHealthChecks("/healthz", ready probe at "/readyz")

API contracts (concise)
- Public POST /api/public/v1/repair-orders
  - Headers: X-Partner-KeyId, X-Api-Key, X-Timestamp (RFC3339), X-Signature, Idempotency-Key
  - Request: { "number": "RO-10023", "customer": {...}, "vehicle": {...}, "concerns": ["..."] }
  - Response 201: { "id": 123, "number": "RO-10023", "status": "New" }
  - Idempotency: same Idempotency-Key within 24h → 200 with original response
- Public GET /api/public/v1/repair-orders/{number}
  - 200: { "id": 123, "number": "RO-10023", "status": "New", "totals": {...} }
- Private POST /api/private/v1/ai/suggest-estimate
  - Request: { "complaint": "...", "vehicle": {...}, "mileage": 102345 }
  - Stream via SignalR: channel "suggest-estimate:{requestId}" → incremental JSON chunks

Signature calculation (public)
- canonical = method + "\n" + pathAndQuery + "\n" + timestamp + "\n" + sha256Hex(body)
- signature = base64(HMACSHA256(secret, utf8(canonical)))
- Reject if clock skew > 300s or replayed timestamp

Entities → Tables (EF Core)
- Configure precise numeric types for money: decimal(18,2)
- Indexes:
  - Customers: Email (unique when not null), Phone (non-unique)
  - Vehicles: Vin (unique), CustomerId
  - RepairOrders: Number (unique), Status, OpenedAt
  - ROItems: ROId, Type
  - ApiKeys: KeyId (unique), ExpiresAt
  - AuditLogs: (Entity, EntityId, Timestamp desc)

Migrations & seeding
- Initial migration creates all tables and default Owner user mapping
- Seed demo tenant on Development only; no seeds on Production
- Apply migrations on startup if env != Production or guarded by env flag APPLY_MIGRATIONS=true

Observability
- Serilog: Console (dev), JSON file rolling by size, optional Seq endpoint
- Correlation: attach CorrelationId to all logs; include PartnerId/TenantId when present
- Metrics: minimal counters for requests, rate-limit hits, signature failures, AI token usage
- PII redaction: email, phone, vin last 6, addresses; never log raw API keys or signatures

Operations
- Backups: nightly job runs VACUUM, zips app.db, uploads to s3://{tenant-bucket}/backups/yyyy-mm-dd.zip
- Restore: manual operator run — replace app.db from backup, run migrations (if any)
- Rotation: partner keys rotated centrally; POS only receives updated hash registry
- Rate limits (default): public 60 req/min per KeyId; private 600 req/min per tenant

Blazor UI routing (MVP)
- "/" → RO Board (swimlanes, search)
- "/ro/{number}" → RO Detail
- "/customers" → Customers list + create
- "/vehicles" → Vehicles list + create
- Shared: top nav (ROs, Customers, Vehicles), user menu, environment badge

AI details
- Deterministic outputs via JSON schema validation and retries on format errors
- Prompt templates stored server-side; versioned; include guardrails and persona
- Token budgets enforced per request and per tenant daily

Security hardening
- Enforce HTTPS and HSTS in non-Development
- Cookie flags: HttpOnly, Secure, SameSite=Lax; short session idle timeout
- JWT audience/issuer strictly validated; map Cognito groups to app roles
- Public API: explicit allowlist of routes; all others return 404
- CORS: none for public API; private limited to app origin

Deployment (container)
- Dockerfile: multi-stage build, dotnet publish, copy appsettings templates, create app_data volume
- docker-compose.shop.yml:
  - service "pos": image, ports, healthcheck, volumes: ./shop_data:/app/app_data
  - service "backup": runs nightly with AWS creds; depends_on pos: condition: service_healthy
- Environment variables: ASPNETCORE_ENVIRONMENT, ConnectionStrings__Default, Cognito__*, Bedrock__*

Phased implementation checklist
1) Data + Auth
   - Wire EF Core SQLite, create initial migration, add Users mapping table
   - Configure Cognito OIDC (cookie) and JwtBearer (private API)
2) Public API
   - Implement API-key middleware, signature validator, rate limits
   - Endpoints: create/get repair orders; idempotency; OpenAPI (public doc)
3) Private API + UI
   - CRUD for Customers/Vehicles/RO/ROItems; OpenAPI (private doc)
   - Build RO Board and RO Detail pages; shared components
4) AI integration
   - Bedrock client, prompts, SignalR streaming endpoints, UI consume stream
5) Ops
   - Health/ready checks, Serilog, minimal metrics, Dockerfile + compose, nightly backup

Acceptance criteria (MVP)
- Can create/find an RO via public API with valid signature and rate limit observed
- Advisors can log in, view board, open RO, add estimate items
- AI suggest-estimate returns structured items; UI displays and can add to estimate
- Health checks pass; DB persists to mounted volume; nightly backup artifacts appear in S3

DTO shapes (concise)
- CustomerDto:
  - id, firstName, lastName, email?, phone?, address1?, address2?, city?, state?, postalCode?, createdAt
- VehicleDto:
  - id, vin, year, make, model, trim?, mileage?, plate?, customerId
- RepairOrderDto:
  - id, number, status [New|Estimates|Approved|InProgress|Done|Closed], customerId, vehicleId, advisorId?, openedAt, closedAt?, notes?
- RoItemDto:
  - id, roId, type [Labor|Part|Fee], code?, description, qty (>=0), unitPrice (decimal), discount? (0-1), total (computed)
- EstimateDto:
  - id, roId, title, status [Draft|Proposed|Approved|Rejected], total (computed), items: RoItemDto[]

Validation rules
- Email RFC5322-lite, Phone E.164 or local 10 digits; normalize and store canonical
- VIN length 17, uppercase, no I/O/Q; plate length 1..10
- Money uses decimal(18,2); totals computed server-side only
- RO number unique per tenant; status transitions allowed: New→Estimates→Approved→InProgress→Done→Closed (no backward)

Idempotency (public API)
- Table: IdempotencyRecords(Id, Key, RequestHashSha256, ResponseJson, StatusCode, ExpiresAt, CreatedAt)
- On POST with Idempotency-Key:
  - Compute RequestHashSha256(method+path+canonicalBody)
  - If existing non-expired and hash matches → return stored status + response
  - Else process, store response atomically, TTL 24h

Rate limiting defaults
- Public: fixed-window 60/min per X-Partner-KeyId + sliding 600/hour; 429 with Retry-After
- Private: fixed-window 600/min per tenant user; exempt healthz/readyz

SignalR hub contract
- Hub: "/hubs/ai"
- Server→Client events:
  - "suggest-estimate:chunk": { requestId, sequence, itemsPartial[], done: false }
  - "suggest-estimate:complete": { requestId, items[], usage: { inputTokens, outputTokens } }
  - "suggest-estimate:error": { requestId, message }
- Client→Server:
  - none (server-push only for now)

OpenAPI/Swagger setup
- Two docs:
  - "Public API": routes under /api/public; security: ApiKey (headers), sample signature
  - "Private API": routes under /api/private; security: JWT Bearer
- Annotations include enums, examples, and ProblemDetails schema for errors
- UI shows doc selector; disable TryIt for public signing unless mock body is provided

Error handling
- Use RFC7807 ProblemDetails:
  - 400 validation: { type, title, status, traceId, errors{field:[...]}}
  - 401/403 auth: minimal details, never reveal which key failed
  - 429 rate-limit: include Retry-After and bucket info if non-sensitive
  - 500 generic: correlationId returned; see logs for details

DbContext notes
- Enable WAL and busy timeout per-connection
- Use DateTimeOffset Utc everywhere; convert on UI boundaries only
- Configure decimal properties as HasColumnType("decimal(18,2)")

Testing plan
- Unit tests: signature calc, timestamp skew window, HMAC mismatch, idempotency store
- Integration tests: public POST/GET ROs, private CRUD, auth policies
- UI tests: RO board swimlanes movement, detail page add item, totals compute
- Load tests (light): public create ROs at 50 rps for 1 min; verify rate-limit
- Postman collection with pre-request HMAC script; environment vars for keys

Local dev runbook
- dotnet tool restore; dotnet ef migrations add Init; dotnet ef database update
- ASPNETCORE_ENVIRONMENT=Development; ensure app_data/app.db exists; WAL enabled on open
- Launch: dotnet run (Blazor Server); browse to "/" for UI; "/swagger" for docs

Operational runbook
- Rotate partner key registry: update config/registry endpoint or file, warm reload
- Restore from backup: stop container, replace app.db, start, run migrations
- Investigate 429 spikes: check rate-limit logs, adjust per-tenant overrides
- Incident: correlate by CorrelationId; gather structured logs, ProblemDetails traceId

Data retention
- Keep AuditLogs 365 days; RO and financial data retained indefinitely unless purged by policy
- PII export/delete tooling (future): per-customer data subject requests

Backlog (post-MVP)
- Payments integration and invoices
- Technician time tracking and labor rates by skill
- Parts catalogs integration (via partner public API)
- Mobile technician view (private API consumer)
- Multi-tenant admin console (central, outside POS)

Entity relationships and constraints
- Customers 1..* Vehicles (FK Vehicle.CustomerId; on delete: Restrict)
- Customers 1..* RepairOrders (RO.CustomerId; Restrict)
- Vehicles 1..* RepairOrders (RO.VehicleId; Restrict)
- RepairOrders 1..* ROItems (ROItems.ROId; Cascade)
- RepairOrders 1..* Estimates (Estimates.ROId; Cascade)
- Users map CognitoSub→Role; unique index on CognitoSub
- Partners 1..* ApiKeys (ApiKeys.TenantKeyId references Partner.KeyId or local registry key); unique KeyId
- Add RowVersion (byte[]) concurrency token on mutable aggregates: RepairOrders, Estimates

Authorization policies
- Roles: Owner, Advisor, Technician
- Policy "Staff": Owner|Advisor|Technician
- Policy "AdvisorOrAbove": Owner|Advisor
- Policy "OwnerOnly": Owner
- Examples:
  - Manage API keys, backups: OwnerOnly
  - Approve estimates, finalize RO: AdvisorOrAbove
  - Edit RO items: Staff

API conventions
- Content-Type: application/json; Accept required
- Pagination: cursor-based
  - Query: cursor, limit (default 25, max 100)
  - Response: items[], nextCursor?
- Sorting: sort (e.g., "openedAt:desc")
- Filtering: standardized fields (status, q, date ranges openedFrom/openedTo)
- ETags on GET by number/id; If-None-Match supported

Repair order numbering
- Format: "RO-{yyyyMMdd}-{NNNN}" where NNNN is zero-padded sequence per day
- Store both Number and OpenedAt date; unique(Number)
- Sequence allocated in a single-row "Sequences" table within a serializable transaction

SQLite concurrency strategy
- WAL enabled, busy_timeout=5000ms
- Retry SaveChanges on SQLITE_BUSY with exponential backoff (max 3 attempts)
- Use short transactions; avoid long-running read transactions on UI

Money and rounding
- decimal(18,2) for prices and totals
- Line total = round(qty * unitPrice * (1 - discount), 2)
- Estimate/RO totals = sum(line totals); recompute server-side only

Time and localization
- Store DateTimeOffset as UTC; display in local shop time zone
- Persist shop time zone in settings if needed (future)

API versioning and deprecation
- Path-based versioning: /api/public/v1, /api/private/v1
- Deprecation via "Sunset" and "Deprecation" headers; provide docs link

Public API signature example (pseudo)
- canonical = "POST\n/api/public/v1/repair-orders\n2025-01-01T12:00:00Z\n" + sha256Hex(body)
- signature = base64(HMACSHA256(apiSecret, canonical))
- Headers:
  - X-Partner-KeyId: abc123
  - X-Api-Key: key_live_xxx
  - X-Timestamp: 2025-01-01T12:00:00Z
  - X-Signature: <base64>

Example cURL (skeleton)
- Compute signature in client; then:
- curl -X POST https://pos.example.com/api/public/v1/repair-orders \
  -H "Content-Type: application/json" \
  -H "X-Partner-KeyId: abc123" \
  -H "X-Api-Key: key_live_xxx" \
  -H "X-Timestamp: 2025-01-01T12:00:00Z" \
  -H "X-Signature: BASE64_HMAC" \
  -H "Idempotency-Key: 8d5e7b0a-..." \
  -d '{ "number":"RO-20250101-0001", "customer":{...}, "vehicle":{...}, "concerns":["..."] }'

Security test checklist
- Signature validation: tamper body/path/timestamp; ensure 401
- Replay attack with old timestamp (>5m); ensure 401
- Rate-limit bypass attempts; ensure 429 with Retry-After
- Authorization bypass on private endpoints; ensure 403
- Input validation: SQL injection, oversized payloads, path traversal
- Sensitive logging: ensure no secrets/signatures in logs

Project file layout (intended)
- Data/
  - AppDbContext.cs, Entities/*.cs, Configurations/*.cs
- Auth/
  - ApiKeyAuthMiddleware.cs, CognitoConfig.cs, Policies.cs
- Api/Public/
  - RepairOrdersController.cs, CustomersController.cs, VehiclesController.cs
- Api/Private/
  - RepairOrdersController.cs, RoItemsController.cs, CustomersController.cs, VehiclesController.cs, AiController.cs
- AI/
  - BedrockClient.cs, Prompts/*.json, Orchestration/*.cs, Streaming/*
- Components/ and Pages/
  - RoBoard.razor, RoDetail.razor, Customers.razor, Vehicles.razor, shared components
- docs/
  - public-api.md, private-api.md, postman_collection.json