# Multi-Agent Orchestrator POC

This local .NET 10 console POC uses Microsoft Agent Framework. The approved scope includes Bicep provisioning for Azure OpenAI and Microsoft Foundry model resources and developer access. The design and milestone checklist are in [`.docs/`](.docs/), with current implementation status in [`.docs/stories/PROGRESS.md`](.docs/stories/PROGRESS.md).

## Delivery order

Complete application code, infrastructure templates, and offline tests in Phases 1-6 before deploying Azure resources. Deterministic fake model clients support offline implementation checks; they do not establish live model quality or routing accuracy. Final Phase 7 covers deployment approval, provisioning, developer access, direct live verification, the real routing evaluation, and the end-to-end demonstration. Phases 1-5 are complete; Phase 6 diagnostics and offline evaluation is next.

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

### Scheduled jobs

`Scheduling:Jobs` defaults to an empty list. Configure jobs in `appsettings.json`, local user secrets, or equivalent environment variables such as `Scheduling__Jobs__0__Prompt`:

```json
{
  "Scheduling": {
    "Jobs": [
      {
        "JobId": "csharp-tip",
        "Enabled": true,
        "Prompt": "Show a small C# async cancellation example.",
        "IntervalMinutes": 5,
        "RunOnStartup": false
      }
    ]
  }
}
```

`RunOnStartup` defaults to false. Set it to true for an immediate occurrence; with false, the first opportunity is after one interval. Fractional minutes support short demonstrations (for example, `0.1` is six seconds). Intervals must be finite and between 1 ms and 4294967294 ms (about 49.7 days), expressed in minutes. Job IDs must be unique ignoring case, contain 1-64 ASCII letters, digits, hyphens or underscores, and start with a letter or digit. All definitions, including disabled ones, are validated before execution; invalid types, unsupported fields, empty prompts, invalid intervals, and conflicting IDs stop startup with a configuration error. Restart the host after configuration changes.

Scheduling uses in-process recurring intervals, not cron or calendar times. Only enabled jobs run, only while the host is active, and only the exact configured prompt is submitted. Every occurrence has a unique request ID and a fresh independent session. Ambiguous prompts end as `ClarificationRequired` without waiting for input. A job remains active through execution and result persistence; overlapping occurrences receive their own `Skipped` records instead of being queued. Other jobs run independently. There is no missed-run catch-up or recovery after restart.

Outcomes are JSON files named `<JobId>-<RequestId>.json` under `output/scheduled/`, relative to the host content root shown at startup. Each contains the complete answer or controlled diagnostic, status, correlation IDs, timestamps, selected agent when applicable, and available model/token usage. Final files are published atomically and never overwritten. Completed, failed, cancelled, skipped, and clarification-required outcomes are saved when feasible. Shutdown cancels active model work, then allows a separate, bounded best-effort save; persistence failures produce sanitized diagnostics, not a saved-file notification.

Result files may contain sensitive generated text. The output directory is Git-ignored, but is not encrypted or automatically cleaned up. Console notifications contain only job/request IDs, status, and the saved path, never full scheduled prompts or answers.

## Verify offline

```sh
dotnet test MultiAgentOrchestrator.slnx
```

Tests exercise the production direct-request and orchestration paths with `ChatClientAgent` instances backed by test-only scripted `IChatClient` implementations. They capture instructions, messages/context, and output limits; script responses and provider failures; and verify retry bounds, per-attempt timeouts, caller cancellation, invalid configuration, and sanitized outcomes. These fakes need no Azure endpoint, login, or credentials.

The fixed `SpecialistRegistry` contains exactly `General`, `Architecture`, and `CSharp`, each with distinct domain instructions and no external tools. The orchestrator validates structured JSON and the allowlist before dispatching one specialist. Clarification, invalid routing, provider errors, timeouts, and cancellation produce shared outcomes; only provider-supplied token counts are recorded.

Interactive history is isolated by session ID and held only in memory. Every turn is routed again with the retained conversation supplied to both router and specialist. Successful exchanges and clarification questions are retained; failed or canceled exchanges are not. Scheduled requests never read or append interactive history, even if they reuse a session ID, and explicit inherited context is rejected. Offline scenarios cover Architecture -> CSharp -> Architecture context retention, separate sessions, reset/restart, clarification follow-ups, and console lifecycle behavior.

Scheduling tests use a deterministic clock to exercise interval/startup behavior, exact prompt forwarding, fresh request/session IDs, disabled jobs, no restart catch-up, per-job overlap skips, and recovery after terminal outcomes. A hosted short-interval scenario runs the real orchestrator and Agent Framework agents with scripted model clients, then reads completed and clarification results from actual JSON files while checking interactive and prior scheduled history isolation. Additional cases cover all persisted statuses, cancellation, bounded shutdown writes, configuration failures, and sanitized persistence failures.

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

Enabled jobs run alongside the conversation and stop when it ends. To run unattended without reading console input, configure at least one enabled job and use:

```sh
dotnet run --project src/Orchestrator.Poc -- --scheduled-only
```

This mode stays active until Ctrl+C or host shutdown, even with redirected/closed standard input. Both router and specialist model settings are required. For a short live demonstration after Phase 7 deployment approval, use the example job above with `IntervalMinutes` set to `0.1`; inspect the resulting JSON at the path reported in the completion notification. No scheduled answer is printed into the interactive conversation.

For standalone provider/identity verification without routing:

```sh
dotnet run --project src/Orchestrator.Poc -- --direct
```

`--direct` does not start scheduling and cannot be combined with `--scheduled-only`.

The Azure OpenAI and Microsoft Agent Framework package versions are pinned in [`Directory.Packages.props`](Directory.Packages.props). The Foundry project client is pinned to its compatible Azure SDK version there as well. Its Responses API adapter is an evaluation API; live SDK/service compatibility remains a Phase 7 check.
