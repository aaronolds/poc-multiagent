# Examples

## Example 1: Greenfield SaaS API

### User Input

```text
System name: Billing Events Platform
System summary: Internal platform for ingesting billing events from multiple products and exposing normalized billing records to finance systems.
Functional requirements:
- ingest billing events from 6 product services
- validate and normalize incoming events
- support replay of historical events
- expose billing records to downstream finance tools
Non-functional requirements:
- at-least-once ingestion
- auditability
- support 10 million events per day
Constraints:
- AWS preferred
- PostgreSQL allowed
- must support SOC 2 controls
External integrations:
- Stripe
- NetSuite
Deployment environment: AWS
```

### Expected Output Characteristics

- event-driven ingestion design
- explicit normalization pipeline
- durable event storage or replay strategy
- finance export interface design
- audit logging and access control considerations
- open questions about retention, latency, and ownership boundaries

## Example 2: Existing Monolith Decomposition

### User Input

```text
We have a Rails monolith that handles user accounts, projects, notifications, and reporting.
We want to split reporting into a separate service first.
Constraints:
- minimize operational overhead
- keep a single sign-on experience
- avoid breaking the existing public API
Requirements:
- reporting workloads must not impact transactional traffic
- reports can be eventually consistent by up to 15 minutes
```

### Expected Output Characteristics

- incremental extraction strategy
- clear separation between transactional and analytical concerns
- data sync approach with bounded staleness
- auth continuity plan
- rollback and coexistence strategy

## Example 3: Sparse Input

### User Input

```text
Create an architecture document for a mobile app backend for appointment booking.
```

### Expected Output Characteristics

- useful default backend architecture
- assumptions explicitly labeled
- `TBD` only where necessary
- substantial open questions list
- no fabricated scale numbers or compliance claims

## Example 4: ADR Generation (Embedded in Architecture Doc)

### User Input

```text
Generate the main architecture doc and include ADRs for:
- REST vs GraphQL
- PostgreSQL vs DynamoDB
- synchronous vs event-driven integration with the notification service
```

### Expected Output Characteristics

- main architecture document based on the architecture template
- separate ADR for each decision using the full Nygard-format ADR template
- each ADR includes:
  - header with status, date, and decision makers
  - context and problem statement with decision drivers
  - at least 3 considered options per ADR with pros/cons, estimated effort, and recommendation
  - decision outcome with rationale and rejection reasons for alternatives
  - positive and negative consequences with mitigation strategies
  - measurable success metrics
  - risk and mitigation table
  - related decisions linking the ADRs to each other
  - implementation reference pointing to a separate guide (no code in the ADR)
- ADR files named `ADR-NNNN-[slug].md` with sequential numbering
- no implementation code, YAML configs, or step-by-step procedures in any ADR

## Example 5: Standalone ADR Request

### User Input

```text
Create an ADR for choosing between Azure Blob Storage and AWS S3 for our document storage layer.
Context: We need to store user-uploaded documents (PDFs, images) with a 7-year retention policy.
Constraints: must support encryption at rest, RBAC, and audit logging. Budget is limited.
Current state: no existing object storage — documents are stored on a shared NFS mount.
```

### Expected Output Characteristics

- single ADR following the full 10-section Nygard format
- header with status "Proposed", today's date, and placeholder for decision makers
- context section describes the NFS mount problem and retention requirement
- decision drivers cover encryption, RBAC, audit logging, cost, and retention
- at least 3 options evaluated (e.g., Azure Blob, AWS S3, self-hosted MinIO) with pros/cons
- decision outcome with clear rationale referencing the constraints
- consequences section covers both positive (managed service, compliance) and negative (vendor lock-in, egress costs) with mitigations
- success metrics are specific (e.g., "migration complete within Q2", "100% of documents encrypted at rest")
- risk table includes vendor lock-in, migration complexity, and cost overrun risks
- no fabricated SLAs, pricing, or compliance certifications unless provided by the user

## Example 6: Client-Side SPA with BFF

### User Input

```text
System name: HealthTrack Patient Portal
System summary: React SPA for patients to view lab results, schedule appointments, and message providers. Uses a BFF (Backend for Frontend) layer that aggregates data from internal microservices.
Functional requirements:
- view lab results with historical trends
- schedule, reschedule, and cancel appointments
- secure messaging with care providers
- push notifications for new results and appointment reminders
Non-functional requirements:
- WCAG 2.1 AA compliance
- initial page load under 2 seconds on 4G
- JS bundle under 250 KB gzipped
- LCP < 2.5s, INP < 200ms, CLS < 0.1
Constraints:
- React 18+ with TypeScript
- existing OAuth 2.0 / OIDC identity provider
- HIPAA compliance required
- must support latest two versions of Chrome, Firefox, Safari, and Edge
External integrations:
- Epic FHIR API for lab results
- internal scheduling microservice
- internal messaging microservice
Deployment environment: Azure (Static Web Apps for SPA, Azure Container Apps for BFF)
```

### Expected Output Characteristics

- BFF aggregation layer with clear API surface between SPA and backend
- client-side state management approach (e.g., React Query, Zustand, or Redux)
- Accessibility section (§8) populated with WCAG 2.1 AA targets, screen reader and keyboard navigation requirements, automated axe-core scanning in CI, and manual audit cadence
- Performance Budget section (§10) populated with the stated LCP/INP/CLS targets, 250 KB bundle budget, Lighthouse CI enforcement, and synthetic monitoring approach
- Testing Strategy section (§12) covering component tests, integration tests against mocked BFF, E2E tests with Playwright, accessibility scans in CI, and load testing the BFF
- security section addressing HIPAA, token storage (no localStorage for tokens), CSP headers, and FHIR API auth
- open questions about push notification delivery mechanism, offline support, and Epic FHIR rate limits

## Example 7: Bad vs Good Excerpts

This example shows side-by-side comparisons of common quality problems and their corrections. Use these as calibration references when reviewing output.

### Fabricated Specifics vs Honest TBDs

**Bad:**

> The system will achieve 99.99% uptime with p99 latency of 45 ms. All data is encrypted using AES-256-GCM and complies with SOC 2 Type II and HIPAA.

**Good:**

> Uptime and latency targets: TBD — to be confirmed with the SRE team. Encryption at rest is assumed (specific cipher to be confirmed). Compliance requirements: TBD — the user mentioned healthcare data but has not confirmed whether HIPAA applies.

**Why:** The bad excerpt fabricates specific SLAs, latency numbers, and compliance certifications the user never provided. Rule 10 prohibits this.

### Generic Architecture vs Driver-Informed Architecture

**Bad:**

> The system uses a microservices architecture with an API gateway, message queue, and relational database. This is a modern, scalable approach.

**Good:**

> The system uses event-driven microservices to satisfy the at-least-once ingestion requirement and the need to replay historical events (see §3.2). An API gateway fronts the ingest endpoints to enforce rate limiting and auth. A durable message broker (e.g., Kafka or SQS with DLQ) decouples ingestion from normalization, supporting the 10M events/day throughput target. PostgreSQL stores normalized billing records, chosen for its strong transactional guarantees and the team's existing operational familiarity.

**Why:** The good excerpt traces each choice back to a specific driver. Every component earns its place.

### Missing Tradeoffs vs Explicit Tradeoff Analysis

**Bad:**

> We chose PostgreSQL for the database.

**Good:**

> We chose PostgreSQL over DynamoDB and MongoDB. PostgreSQL provides ACID transactions needed for billing accuracy and supports the existing team's SQL expertise (lower ramp-up cost). The tradeoff is higher operational burden for scaling beyond the current 10M events/day target compared to DynamoDB's managed scaling. If throughput requirements grow 10x, revisit this decision (see Open Questions §15).

**Why:** The bad excerpt states a choice with no rationale or alternatives. The good excerpt justifies the choice, names alternatives, and identifies when the decision should be revisited.

### Vague NFRs vs Measurable NFRs

**Bad:**

> The system should be fast and reliable.

**Good:**

> - API response time: p95 < 200 ms for read endpoints, p95 < 500 ms for write endpoints (TBD — confirm with product)
> - Availability target: 99.9% measured monthly (TBD — confirm SLA with stakeholders)
> - Recovery time objective: < 1 hour for full service restoration (Assumption — based on similar internal systems)

**Why:** The bad excerpt is untestable. The good excerpt provides specific, measurable targets and flags which are confirmed vs assumed.

## Example 8: ADR Cross-Referencing

### User Input

```text
Create ADRs for our e-commerce platform decisions:
1. Choosing between a monolith and microservices architecture
2. Selecting the API style (REST vs GraphQL vs gRPC)
3. Choosing the primary database (PostgreSQL vs CockroachDB vs Aurora)
Note: The API style decision depends on the architecture decision. The database decision also depends on the architecture decision.
```

### Expected Output Characteristics

- three ADRs with sequential numbering:
  - `ADR-0001-monolith-vs-microservices.md`
  - `ADR-0002-api-style-selection.md`
  - `ADR-0003-primary-database-selection.md`
- ADR-0001 Related Decisions section includes:
  - **Influences**: ADR-0002 (API style depends on whether services communicate internally), ADR-0003 (database-per-service vs shared database depends on architecture)
- ADR-0002 Related Decisions section includes:
  - **Depends On**: ADR-0001 (if microservices chosen, internal gRPC + external GraphQL may differ from monolith's single REST API)
  - **Influences**: none or future ADR for API versioning
- ADR-0003 Related Decisions section includes:
  - **Depends On**: ADR-0001 (microservices may favor database-per-service, affecting whether CockroachDB's distributed nature is valuable)
  - **Influences**: future capacity planning and data migration ADRs
- each ADR's context section references the other ADRs where the dependency affects the analysis
- all three ADRs have status "Proposed" (default for generated ADRs)
- decision outcome in ADR-0002 and ADR-0003 explicitly states how the choice in ADR-0001 influenced the recommendation
- implementation guide reference included for migration steps
