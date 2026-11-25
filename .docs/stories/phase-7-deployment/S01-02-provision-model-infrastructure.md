# S01-02: Provision Azure model infrastructure and developer access

**Story:** As a developer, I want repeatable infrastructure provisioning so the POC can create and access its own model resources instead of assuming they already exist.

**Execution phase:** 7. Prepare and validate templates during Phase 1 (S01-04), but do not deploy until Phase 6 code readiness is complete. Recheck model availability, quota, and pricing before requesting deployment approval.

**Acceptance criteria**
- Parameterized Azure Bicep provisions Azure OpenAI and/or Microsoft Foundry resources and model deployments; the operator can select either provider or both.
- Region, resource/project names, model format/name/version, deployment SKU, and capacity are parameters so deployment can be matched to regional availability and quota.
- The existing local developer identity receives only the roles needed to invoke the selected model endpoints; no API keys or credentials are provisioned or committed.
- Endpoints use public connectivity with Entra authentication and RBAC. Private networking and Azure hosting for the console remain out of scope.
- Setup documentation covers Azure CLI/Bicep prerequisites, subscription and region selection, identity/principal discovery, deployment preview, endpoint/deployment outputs, access verification, and cleanup.
- Before creating billable Azure resources, the operator reviews the Bicep deployment preview and confirms the selected models, region, and expected costs.

**Dependencies:** Phase 6 exit gate; Azure subscription and permissions to create the selected resources and role assignments; explicit approval of the deployment preview and current costs.

**Traceability:** PRD M7, INF-01–04, KPI-08, NFR-10; plan phase 7 and section 8.
