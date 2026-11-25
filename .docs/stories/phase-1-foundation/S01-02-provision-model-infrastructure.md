# S01-02: Provision Azure model infrastructure and developer access

**Story:** As a developer, I want repeatable infrastructure provisioning so the POC can create and access its own model resources instead of assuming they already exist.

**Acceptance criteria**
- Parameterized Azure Bicep provisions Azure OpenAI and/or Microsoft Foundry resources and model deployments; the operator can select either provider or both.
- Region, resource/project names, model format/name/version, deployment SKU, and capacity are parameters so deployment can be matched to regional availability and quota.
- The existing local developer identity receives only the roles needed to invoke the selected model endpoints; no API keys or credentials are provisioned or committed.
- Endpoints use public connectivity with Entra authentication and RBAC. Private networking and Azure hosting for the console remain out of scope.
- Setup documentation covers Azure CLI/Bicep prerequisites, subscription and region selection, identity/principal discovery, deployment preview, endpoint/deployment outputs, access verification, and cleanup.
- Before creating billable Azure resources, the operator reviews the Bicep deployment preview and confirms the selected models, region, and expected costs.

**Dependencies:** S00-01; Azure subscription and permissions to create the selected resources and role assignments.  
**Traceability:** PRD INF-01–04, KPI-08, NFR-10; plan phases 0–1 and section 8.
