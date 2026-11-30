# Azure model infrastructure

`main.bicep` provisions Azure OpenAI, Microsoft Foundry, or both in an existing resource group. It creates model deployments and grants the selected existing developer user only the model-invocation role: **Cognitive Services OpenAI User** on the Azure OpenAI resource and/or **Foundry User** on the Foundry project. Both providers use public endpoints, Microsoft Entra authentication, and disabled local/key authentication.

No Azure resources have been deployed. Prepare templates and validate them offline during implementation; run the Azure resource-creation, preview, deployment, and live verification commands below only in final Phase 7, after application code and offline checks are complete. Review current model availability, region, quota, pricing, and the deployment preview and obtain explicit approval before deploying. A Bicep `what-if` preview is not a price quote and cannot guarantee model availability or quota.

## Offline preparation (Phases 1-6)

Validate the templates and example parameters without an Azure deployment:

```sh
az bicep build --file infra/main.bicep --stdout > /dev/null
az bicep lint --file infra/main.bicep
az bicep build-params --file infra/parameters.example.bicepparam --stdout > /dev/null
```

Prepare local parameters and setup instructions, but defer Azure write operations and live access checks until Phase 7. Earlier model selections and cost estimates must be rechecked then.

## Deployment prerequisites (Phase 7)

- Azure CLI with Bicep support (`az bicep version`), and the .NET 10 SDK.
- An Azure subscription and permission to create Cognitive Services resources/model deployments and role assignments at the target scopes. Role assignments require permissions such as Owner or User Access Administrator.
- An existing developer user signed in with Azure CLI (`az login`).

Select the intended subscription explicitly; do not rely on the current CLI default:

```sh
az login
az account list --output table
az account set --subscription <subscription-id>
az account show --query '{subscription:id, name:name, tenant:tenantId}' --output json
```

Choose a region after checking that the selected model/version and deployment SKU are offered there and that the subscription has sufficient quota. Use the Microsoft Foundry model catalog and the Azure pricing page to review availability and expected charges. Model deployment costs depend on the selected model, SKU, capacity, and usage; capacity units and billing behavior differ across deployment SKUs.

## Configure and preview (Phase 7)

Create a dedicated resource group in the selected subscription and region. Creating a resource group does not deploy model resources:

```sh
az group create --name <resource-group> --location <region>
```

Copy `parameters.example.bicepparam` to `parameters.local.bicepparam` and replace its placeholder values. Set `providerSelection` to `AzureOpenAI`, `Foundry`, or `Both`. The unused provider's values remain required by the parameter file but are not deployed. Choose the account/project names, model format/name/version, deployment name, SKU, and capacity from current regional availability. Do not put credentials in the parameter file.

Get the object ID of the signed-in developer **user** (not the tenant or subscription ID):

```sh
az ad signed-in-user show --query id --output tsv
```

Put that value in `principalObjectId`. The template assumes a user principal and does not create an identity or credentials.

Before deploying, run and inspect the preview:

```sh
az deployment group what-if \
  --name model-infrastructure-preview \
  --resource-group <resource-group> \
  --template-file infra/main.bicep \
  --parameters infra/parameters.local.bicepparam
```

Confirm the resource names, location, model formats/names/versions, SKUs, capacity, and role assignment scopes. Separately review current Azure pricing and quota; `what-if` does not report costs. Do not proceed unless the intended subscription and expected charges are acceptable.

## Deploy and verify (Phase 7)

Only after Phase 6 code readiness and explicit approval of the preview and current costs, deploy using the same parameters:

```sh
az deployment group create \
  --name model-infrastructure \
  --resource-group <resource-group> \
  --template-file infra/main.bicep \
  --parameters infra/parameters.local.bicepparam \
  --output json
```

Record the deployment outputs `azureOpenAIEndpoint`, `azureOpenAIDeployment`, `foundryProjectEndpoint`, and `foundryDeploymentOutput`. Empty outputs mean that provider was not selected. Allow time for role assignment propagation, then set the local application configuration for the provider you selected:

```sh
# Azure OpenAI
Models__Specialist__Provider=AzureOpenAI
Models__Specialist__Endpoint=<azureOpenAIEndpoint>
Models__Specialist__DeploymentName=<azureOpenAIDeployment>

# Or Microsoft Foundry
Models__Specialist__Provider=Foundry
Models__Specialist__Endpoint=<foundryProjectEndpoint>
Models__Specialist__DeploymentName=<foundryDeploymentOutput>
```

Set these as environment variables in the local shell or use .NET user secrets; do not commit them. Verify the configured provider and endpoint by running `dotnet run --project src/Orchestrator.Poc -- --direct` and submitting a direct test prompt. This exercises the application's `DefaultAzureCredential` and the assigned inference role without exposing an access token or API key. Configure the corresponding router settings before using the default routed mode.

## Cleanup

After confirming the resource group contains only resources created for this POC, remove that dedicated group to stop further resource charges:

```sh
az group delete --name <resource-group> --yes
```

Resource deletion can be irreversible. Do not run this against a shared or pre-existing resource group.
