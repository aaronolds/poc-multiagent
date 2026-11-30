# Multi-Agent Orchestrator POC

This local .NET 10 console POC uses Microsoft Agent Framework. The approved scope includes Bicep provisioning for Azure OpenAI and Microsoft Foundry model resources and developer access. The design and milestone checklist are in [`.docs/`](.docs/), with current implementation status in [`.docs/stories/PROGRESS.md`](.docs/stories/PROGRESS.md).

## Delivery order

Complete application code, infrastructure templates, and offline tests in Phases 1-6 before deploying Azure resources. Deterministic fake model clients support offline implementation checks; they do not establish live model quality or routing accuracy. Final Phase 7 covers deployment approval, provisioning, developer access, direct live verification, the real routing evaluation, and the end-to-end demonstration. Phases 1-4 are complete; Phase 5 scheduled prompts is next.

## Requirements

- .NET 10 SDK
- Azure CLI and Bicep
- For Phase 7 deployment only: an Azure subscription with permission to create model resources/deployments and RBAC assignments
- For Phase 7 live verification only: an Azure developer identity available to `DefaultAzureCredential` (for example, `az login`)

## Infrastructure status

Parameterized Bicep templates for Azure OpenAI and Microsoft Foundry are in [`infra/`](infra/README.md). They have not been deployed. Deployment is deferred to Phase 7, after code and offline verification are complete; recheck the selected subscription, region, model/SKU availability, and pricing and approve the deployment preview before creating resources. See [S01-02](.docs/stories/phase-7-deployment/S01-02-provision-model-infrastructure.md) for the acceptance criteria. No pre-existing model endpoint is assumed.

## Configure

Set model settings with environment variables or local .NET user secrets; do not put credentials in checked-in files. Routed execution requires independently configured router and specialist settings. Standalone `--direct` verification requires only specialist settings.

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

For routed execution, configure the corresponding `Models__Router__*` values independently, including provider, endpoint, and deployment name. Timeouts are in seconds. Direct requests and router calls use bounded transient retries; malformed router output is retried at most once. Routed specialist invocations are never replayed, even with a positive specialist retry setting, to preserve exactly-one dispatch. Provider SDK automatic retries are disabled so they cannot multiply the application retry budget. The default configuration contains no credentials.

## Verify offline

```sh
dotnet test MultiAgentOrchestrator.slnx
```

Tests exercise the production direct-request and orchestration paths with `ChatClientAgent` instances backed by test-only scripted `IChatClient` implementations. They capture instructions, messages/context, and output limits; script responses and provider failures; and verify retry bounds, per-attempt timeouts, caller cancellation, invalid configuration, and sanitized outcomes. These fakes need no Azure endpoint, login, or credentials.

The fixed `SpecialistRegistry` contains exactly `General`, `Architecture`, and `CSharp`, each with distinct domain instructions and no external tools. The orchestrator validates structured JSON and the allowlist before dispatching one specialist. Clarification, invalid routing, provider errors, timeouts, and cancellation produce shared outcomes; only provider-supplied token counts are recorded.

Interactive history is isolated by session ID and held only in memory. Every turn is routed again with the retained conversation supplied to both router and specialist. Successful exchanges and clarification questions are retained; failed or canceled exchanges are not. Scheduled requests never read or append interactive history, even if they reuse a session ID, and explicit inherited context is rejected; actual scheduling is deferred to Phase 5. Offline scenarios cover Architecture -> CSharp -> Architecture context retention, separate sessions, reset/restart, clarification follow-ups, and console lifecycle behavior.

Validate Bicep and the example parameters with the [offline infrastructure commands](infra/README.md#offline-preparation-phases-1-6). Offline checks do not verify live authentication, provider SDK/service compatibility, answer quality, or routing accuracy; those remain Phase 7 acceptance requirements.

## Run (Phase 7 live verification)

After deployment and developer access are approved and verified:

```sh
dotnet run --project src/Orchestrator.Poc
```

Enter prompts in a conversation loop. Each response displays the selected specialist and answer, a clarification question, or a sanitized failure. Answer a clarification with another prompt; routing is reevaluated with the original prompt and question retained.

For example:

```text
Design a resilient Service Bus consumer.
Now implement that design in C#.
Explain why this implementation is resilient.
/reset
/exit
```

`/reset` clears the current history and starts a new session. `/exit`, end of input, or Ctrl+C ends the conversation. History is not saved to disk and is lost on exit or restart. All retained turns are forwarded without truncation or summarization, so use `/reset` for long conversations that approach the model's context limit. There is no offline interactive model mode; scripted model responses are test-only.

For standalone provider/identity verification without routing:

```sh
dotnet run --project src/Orchestrator.Poc -- --direct
```

The Azure OpenAI and Microsoft Agent Framework package versions are pinned in [`Directory.Packages.props`](Directory.Packages.props). The Foundry project client is pinned to its compatible Azure SDK version there as well. Its Responses API adapter is an evaluation API; live SDK/service compatibility remains a Phase 7 check.
