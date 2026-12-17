# Government Data AI Worker

This separate worker enriches existing `dbo.Opportunities` rows and analyzes existing contract and spending awards, including USAspending assistance awards. It does not call or modify the ingestion service. Its profile, embedding, recompete, competitor-profile, and recommendation processors run independently and poll the database, so one processor can retry without blocking another. Model types and files under `Models` use the `Ai` prefix to distinguish worker models from ingestion/API models.

## Configuration

Non-secret settings are in `appsettings.json`. Provide the Azure OpenAI API key through .NET user secrets, environment variables, or another secure configuration provider; do not put credentials in `appsettings.json`:

- `ConnectionStrings__DefaultConnection` — SQL Server connection string; the same key is used by `DataIngestionApi` and `GovernmentDataAssistant.Api`. No connection credentials are stored in the checked-in settings file.
- `AzureOpenAI__Endpoint` — HTTPS Azure OpenAI resource root, such as `https://your-resource.openai.azure.com` (no deployment or API path); a default is in `appsettings.json`.
- `AzureOpenAI__ApiKey` — Azure OpenAI API key.
- `AzureOpenAI__DeploymentName` — deployed chat model for opportunity profiles; a default is in `appsettings.json`.
- `ContractSummaries__ModelVersion` — optional summary model/version label, defaulting to the deployment name. Keep it identical in the Assistant API and worker, and change it whenever the deployed model changes in place.
- `AzureOpenAI__EmbeddingDeploymentName` — deployed embedding model.
- `AzureOpenAI__EmbeddingVersion` — model/version label persisted with vectors, up to 50 characters (for example `text-embedding-3-small`). Set this and the embedding deployment in `appsettings.json` or a secure configuration provider; update the version when changing the embedding model/version to reprocess vectors.

For local development, set secrets from this project directory with `dotnet user-secrets set`. In deployed environments, use a secret store or secure configuration provider. The worker currently uses API-key authentication.

Polling interval and batch size are configured in `appsettings.json` under `GovernmentDataAiWorker`. Defaults are 60 seconds and 25 records per batch.

The chat-model processors share an in-process cooldown when Azure OpenAI returns HTTP 429. They honor `Retry-After` and Azure millisecond retry headers, with up to three automatic retries within a 30-second budget; longer delays are deferred. Opportunity scoring pauses and revisits pending records after a rate limit rather than continuing through the batch. The embedding deployment has its own quota and is not included in this shared chat cooldown. Separate app instances and other applications are not coordinated; persistent throttling may require more Azure quota or less workload.

## Hosting

The worker is an ASP.NET Core app that keeps its processors running as hosted background services and exposes `GET /health` for App Service health monitoring. Deploy it as a separate Azure App Service Web App, configure the Health check path as `/health`, and enable Always On so the polling services continue running. Store the database connection string and Azure OpenAI settings in App Service application settings (or a linked Key Vault), using the configuration keys above. Run a single App Service instance until multi-instance claim/lease coordination is introduced; do not enable autoscaling to multiple instances.

## Opportunity profiles

The profile processor uses Azure OpenAI Structured Outputs and upserts into `dbo.AIOpportunityProfiles`. Grants.gov grant details (including source-listed eligible applicant types, funding instruments, funding categories, and assistance listings) are supplied separately from the description. The model must keep eligibility criteria distinct from capability fit and must not claim that a business qualifies unless company evidence establishes it. It retries failed rows on later sweeps and avoids persisting a profile if the source opportunity changed during generation.

## Opportunity embeddings

The embedding processor independently selects opportunities that have no vector, have changed since the saved source timestamp, or have an embedding version different from the configured version. It embeds the title, agency, NAICS code, set-aside code, and description using Azure OpenAI's `/openai/v1/embeddings` endpoint, bounding the composed text input to 6,000 characters. The JSON vector, model/version label, source timestamp, and creation time are saved idempotently in `dbo.AIOpportunityEmbeddings`. Existing table schema must include `EmbeddingJson` and `SourceLastSyncedUtc`; the SQL project updates its table definition.

## Contract recompetes

The recompete processor independently selects contract awards with no AI estimate or with a source `LastSyncedUtc` different from the saved source timestamp. It sends award identifiers, incumbent/vendor, agency, award value, contract type, NAICS/set-aside, and signed/effective/completion dates to Azure OpenAI using Structured Outputs. The model may return no estimated recompete date when the award record does not support a reliable estimate; such results have zero confidence and no preparation date. The incumbent vendor is copied from the award record, not generated by AI. Results are idempotently upserted into `dbo.AIContractRecompetes` by `ContractAwardId`, with a source timestamp check to reject stale estimates.

## Contract summaries

The summary processor handles only explicitly requested SAM and verified USAspending contract awards. It claims one queued item per polling interval with a five-minute lease and up to three attempts, re-verifies USAspending contract identity, and submits a bounded source snapshot to Azure OpenAI. Before saving, it rechecks the input hash and lease; changed source data or an expired lease cannot overwrite the cache. Prompt version, model-version label, and generation time are stored with each summary. No summary backfill runs. After three failures the user can explicitly retry. Other processors still require the single-instance hosting guidance above.

## Competitor profiles

The competitor-profile processor derives observed metrics deterministically from `dbo.ContractAwards`; this table has no narrative or model-generated fields, so no additional AI request is made. It groups awards by `VendorName` (falling back to `AwardeeName`), ranks the ten most frequent NAICS codes and awarding agencies, and sums observed `AwardAmount` values into `TotalObservedAwards`. This is a net sum and may be negative when source awards contain negative adjustments; those values are retained rather than discarded. It refreshes profiles when the source awards' latest `LastSyncedUtc` changes. The upsert verifies that timestamp before saving. Existing profiles are keyed uniquely by vendor name.

## Company profiles

The company-profile processor identifies companies by UEI from `ContractAwards`/`ContractAwardVendors` and `SpendingAwards`/`SpendingAwardRecipients`. It sends the legal/recorded name and aggregated procurement evidence (observed award count/value, common NAICS codes and agencies, recent award descriptions, and USAspending award type/assistance-listing data) to Azure OpenAI Structured Outputs. The response populates `ExecutiveSummary`, `CoreCapabilitiesJson`, `IndustryKeywordsJson`, `PreferredAgenciesJson`, and `PreferredNAICSJson`. The model is instructed to infer only from the evidence and to state uncertainty rather than invent capabilities or certifications; prior assistance awards are not proof of eligibility for future grants. Profiles are upserted by UEI, preserving `CompanyId` so dependent agency recommendations remain linked, and refreshed when source awards change. Entries without an observed UEI are skipped because a stable company identity cannot be assigned safely.

## Agency recommendations

The agency-recommendation processor scores each company profile against each agency found in stored opportunities, SAM contract awards, or USAspending awards. It uses company capabilities, industry keywords, preferred agencies/NAICS, and observed source activity as evidence. Azure OpenAI Structured Outputs returns a score from 0 to 100 and a rationale object containing supporting evidence and uncertainties; the score is an alignment indicator, not a guarantee of success. Recommendations are keyed by company and agency and refreshed when either the company profile or observed agency source data changes. The company profile processor creates `AICompanyProfiles` rows for companies identified by UEI from contract and spending award recipient data; agencies are recommended for those generated company profiles.

## Opportunity scores

The opportunity-score processor compares each `AICompanyProfiles` record to each opportunity with a current `AIOpportunityProfiles` record. It uses company capabilities, industry and preferred NAICS/agencies, opportunity requirements, set-aside, and AI profile fields. Azure OpenAI Structured Outputs generates a 0-100 fit score, a score-band recommendation (`Strong Fit`, `Potential Fit`, or `Not Recommended`), and evidence/risk rationale. Inputs are treated as untrusted text; scores are evidence-based indicators, not guarantees. Results are uniquely keyed by `(CompanyId, OpportunityId)` and recalculated when the company profile, opportunity AI profile, or source opportunity changes. A score is persisted only if the input snapshots are still current; the opportunity AI profile must also be at least as recent as the underlying opportunity.

For user company profiles with declared `CompanyProfiles.Capabilities`, a separate processor uses those capabilities as the primary fit signal and linked `AICompanyProfiles` award evidence only as corroboration. It can score profiles that have no linked UEI/AI profile. These results are keyed by `(CompanyProfileId, OpportunityId)` in `CompanyProfileOpportunityScores`, and are refreshed when the declared profile, linked government profile, opportunity AI profile, or source opportunity changes. Profiles without declared capabilities continue to use the shared UEI-derived scores; profiles with neither source are not eligible for company-specific matching.

Grant scoring receives the source-listed eligible applicant types as grant criteria, separately from company capabilities and award history. Scores are fit indicators, not a determination of legal or program eligibility; the assistant and digest must retain that distinction.

Publish the SQL project containing the AI profile, embedding, recompete, competitor-profile, agency-recommendation, company-profile, and opportunity-score procedures before starting the worker. The project updates `AIContractRecompetes` with a source timestamp, foreign key, and unique award index; `AICompetitorProfiles` with a source timestamp and unique vendor-name index; `AICompanyProfiles` with UEI/name/source columns and a unique UEI index; `AIAgencyRecommendations` with source timestamps, a company-profile foreign key, and a unique company/agency index; and the shared and profile-scoped opportunity-score tables with source timestamps, foreign keys, and unique company/opportunity indexes. Source timestamp checks reject results generated from stale source data. Deploy a single worker instance per database until multi-instance claim/lease coordination is introduced.
