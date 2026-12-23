# Government Data AI Worker

This separate worker enriches selected existing `dbo.Opportunities` rows and handles explicitly requested contract analyses. It does not call or modify the ingestion service.

**Not deployment-ready:** a synthetic Azure SQL upgrade rehearsal, real full-text shortlist test, fake-AI worker run, and deleted-test-database restore verification passed. Production recovery planning, broader full-text, representative production-scale, authenticated UI, and live-email validation remain outstanding. A synthetic common-keyword test showed significant database reads; it is not a nationwide-scale benchmark. Do not deploy until these checks and the coordinated SQL/API rollout are completed.

## Configuration

Non-secret settings are in `appsettings.json`. Provide the Azure OpenAI API key through .NET user secrets, environment variables, or another secure configuration provider; do not put credentials in `appsettings.json`:

- `ConnectionStrings__DefaultConnection` — SQL Server connection string; the same key is used by `DataIngestionApi` and `GovernmentDataAssistant.Api`. No connection credentials are stored in the checked-in settings file.
- `AzureOpenAI__Endpoint` — HTTPS Azure OpenAI resource root, such as `https://your-resource.openai.azure.com` (no deployment or API path); a default is in `appsettings.json`.
- `AzureOpenAI__ApiKey` — Azure OpenAI API key.
- `AzureOpenAI__DeploymentName` — deployed chat model for opportunity profiles; a default is in `appsettings.json`.
- `ContractSummaries__ModelVersion` — optional summary model/version label, defaulting to the deployment name. Keep it identical in the Assistant API and worker, and change it whenever the deployed model changes in place.
- `OpportunityAi__ModelVersion` — optional opportunity-model version, defaulting to the chat deployment name. Keep it identical in the API and worker and change it when the model behind the deployment changes.
- `ProfileAi__ModelVersion` — optional company/agency model version, defaulting to the chat deployment name. Set the same value in the API and worker and update it when the model behind the deployment changes.
- `AzureOpenAI__EmbeddingDeploymentName` — deployed embedding model.
- `AzureOpenAI__EmbeddingVersion` — model/version label persisted with vectors, up to 50 characters (for example `text-embedding-3-small`). Set this and the embedding deployment in `appsettings.json` or a secure configuration provider; update the version when changing the embedding model/version to reprocess vectors.

For local development, set secrets from this project directory with `dotnet user-secrets set`. In deployed environments, use a secret store or secure configuration provider. The worker currently uses API-key authentication.

Polling interval and batch size are configured in `appsettings.json` under `GovernmentDataAiWorker`. Defaults are 60 seconds and 25 records per batch.

Participating API and worker instances use a SQL-backed estimated usage guard for chat and embeddings. The initial policy is $20/day, $500/month, 2,000 starts/minute, and 50 chargeable or unresolved scoring attempts per company/day; see [the seed script](../Database/ai-usage-policy.sql). The seed does not change an existing policy; the application enforces a maximum of 50 scoring attempts even if that policy specifies more, while a lower configured limit still applies. Azure may impose lower quotas. Estimates exclude other applications and charges before activation and are not an Azure billing cap. Missing policy/pricing and ledger failures fail closed. Uncertain request outcomes retain their reservations.

## Hosting

The worker is an ASP.NET Core app that keeps its processors running as hosted background services and exposes `GET /health` for App Service health monitoring. Deploy it as a separate Azure App Service Web App, configure the Health check path as `/health`, and enable Always On so the polling services continue running. Store the database connection string and Azure OpenAI settings in App Service application settings (or a linked Key Vault), using the configuration keys above. Run a single App Service instance until multi-instance claim/lease coordination is introduced; do not enable autoscaling to multiple instances.

## Opportunity profiles

For each requested company analysis, the shortlist scheduler selects open opportunities whose NAICS matches or whose capability words match the SQL Server full-text index. Word matches use the English full-text word breaker; words shorter than four or longer than 100 characters are excluded. Full-text indexing is asynchronous. NAICS matches are selected first; keyword groups are processed in alphabetical order with newest opportunities first within each group. It generates and caches profiles and embeddings only for selected opportunities, and reuses them across customers. Source hashes and prompt/model versions determine freshness; sync timestamps alone do not invalidate these results.

## Opportunity embeddings

Embeddings are generated only for shortlisted opportunities and cached by source hash and embedding version.

## Contract recompetes

The recompete processor handles explicitly requested SAM award analyses only; it does not backfill awards. The cached result is checked against the source hash and prompt/model version. An estimate is not a guaranteed recompete.

## Contract summaries

The summary processor handles only explicitly requested SAM and verified USAspending contract awards. It claims one queued item per polling interval with a five-minute lease and up to three attempts, re-verifies USAspending contract identity, and submits a bounded source snapshot to Azure OpenAI. Before saving, it rechecks the input hash and lease; changed source data or an expired lease cannot overwrite the cache. Prompt version, model-version label, and generation time are stored with each summary. No summary backfill runs. After three failures the user can explicitly retry. Other processors still require the single-instance hosting guidance above.

## Competitor profiles

Each request snapshots at most 30 vendors with awards matching the company's primary or fresh award-derived NAICS codes, excluding vendors identified as the company itself. Vendors are selected by matching award count, highest first, with vendor name breaking ties. Aggregation derives metrics from `dbo.ContractAwards` without an AI request, ranks the ten most frequent NAICS codes and agencies, and sums observed award amounts, including negative adjustments. Results are fenced by request lease and source evidence; changed vendor evidence is reprocessed before advancing and withheld from the assistant if it later changes. The NAICS and vendor-prefix indexes and queries require representative-scale performance validation.

## Company profiles

The company-profile processor considers UEIs linked to active customers. It sends the recorded name and aggregated procurement evidence to Azure OpenAI. A content hash of that evidence, plus prompt and model versions, controls freshness; the content hash is rechecked before persistence. Sample awards are ordered by source award date, with stable tie-breaking. Existing profiles without a hash or versions are regenerated once. Award history is not proof of eligibility.

## Agency recommendations

Each request snapshots at most ten agencies from current company scores, skips agency analysis without company award evidence, and completes only after selected recommendations are current. The worker hashes the company fields and aggregated agency input, rechecks the hash before saving, and excludes stale or version-mismatched results from the assistant.

## Opportunity scores

Scores are generated for shortlisted customer/opportunity pairs and cached in `CompanyProfileOpportunityScores`. A company can qualify using NAICS alone; linked government award evidence is optional. The shared daily guard limits scoring attempts, and scores are checked against customer and opportunity source hashes and prompt/model versions before being used.

Shortlisted work is tied to a company analysis request version. Superseded requests cannot save new results, and analysis remains in scoring while items are pending, including when the company daily limit defers them.

Grant scoring receives the source-listed eligible applicant types as grant criteria, separately from company capabilities and award history. Scores are fit indicators, not a determination of legal or program eligibility; the assistant and digest must retain that distinction.

The SQL project is the source of truth for schema and procedures. Deploy it before the matching worker code and grant the worker's SQL identity `EXECUTE` on the procedures it uses, including the shortlist and shared AI usage and contract procedures. The checked-in UI SQL mirror is not yet updated for this work; do not use it to deploy these changes. The database must support full-text search, and its initial index population consumes database resources. Follow the [database upgrade checklist](../GovernmentDataAssistant.Api/README.md#upgrade-checklist), including the recovery rehearsal, pricing checks, maintenance window, and coordinated application rollout.
