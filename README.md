# Multi-Agent Orchestrator POC

This local .NET 10 console POC uses Microsoft Agent Framework. The approved scope includes Bicep provisioning for Azure OpenAI and Microsoft Foundry model resources and developer access. The design and milestone checklist are in [`.docs/`](.docs/), with current implementation status in [`.docs/stories/PROGRESS.md`](.docs/stories/PROGRESS.md).

## Delivery order

Complete application code, infrastructure templates, and offline tests in Phases 1-6 before deploying Azure resources. Deterministic fake model clients support offline implementation checks; they do not establish live model quality or routing accuracy. Final Phase 7 covers deployment approval, provisioning, developer access, direct live verification, the real routing evaluation, and the end-to-end demonstration. Fake model test support is planned, not yet implemented.

## Requirements

- .NET 10 SDK
- Azure CLI and Bicep
- For Phase 7 deployment only: an Azure subscription with permission to create model resources/deployments and RBAC assignments
- For Phase 7 live verification only: an Azure developer identity available to `DefaultAzureCredential` (for example, `az login`)

## Infrastructure status

Parameterized Bicep templates for Azure OpenAI and Microsoft Foundry are in [`infra/`](infra/README.md). They have not been deployed. Deployment is deferred to Phase 7, after code and offline verification are complete; recheck the selected subscription, region, model/SKU availability, and pricing and approve the deployment preview before creating resources. See [S01-02](.docs/stories/phase-7-deployment/S01-02-provision-model-infrastructure.md) for the acceptance criteria. No pre-existing model endpoint is assumed.

## Configure

Set model settings with environment variables or local .NET user secrets; do not put credentials in checked-in files. The router and specialist settings are independently configurable. The direct-request foundation requires only specialist settings; configure router settings when routing is implemented.

For Azure OpenAI, set `Models__Specialist__Provider` to `AzureOpenAI` and provide an endpoint such as `https://your-resource.openai.azure.com/` (or its `/openai/v1/` URL) and the deployment name.

For Microsoft Foundry, set `Models__Specialist__Provider` to `Foundry` and provide a project endpoint such as `https://your-resource.services.ai.azure.com/api/projects/your-project` and the model deployment name.

Configure these values for `Specialist`:

```text
Models__Specialist__Provider
Models__Specialist__Endpoint
Models__Specialist__DeploymentName
Models__Specialist__TimeoutSeconds
Models__Specialist__MaxOutputTokens
Models__Specialist__MaxRetries
```

When routing is added, configure the corresponding `Models__Router__*` values independently. Timeouts are in seconds. Retry counts are bounded; only transient transport and service failures are retried. The default configuration contains no credentials.

## Run

```sh
dotnet test MultiAgentOrchestrator.sln
dotnet run --project src/Orchestrator.Poc
```

Enter one prompt when prompted. The response is a direct model response; routing and scheduled execution are implemented in later phases.

The Azure OpenAI and Microsoft Agent Framework package versions are pinned in [`Directory.Packages.props`](Directory.Packages.props). The Foundry project client is pinned to its compatible Azure SDK version there as well.
