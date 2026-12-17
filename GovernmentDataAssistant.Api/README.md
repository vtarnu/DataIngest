# Government Data Assistant API

A separate authenticated API for asking questions about government contract and grant opportunities and the AI enrichment produced by `GovernmentDataAiWorker`. It does not invoke the ingestion service or AI worker, and it does not persist conversation history. Each request is independent and queries current database results through allowlisted, read-only stored procedures.

Contract summaries are an exception to the read-only chat-data flow: an explicit request queues work in the shared database for the AI worker.

Open grant opportunities are sourced from the public Grants.gov `search2` and `fetchOpportunity` APIs. Grants.gov entries share the opportunity-profile and company-scoring pipeline but are stored with a separate source/kind identity and grant-specific eligibility, funding, and assistance-listing details. Only currently posted opportunities are considered; expired grants are excluded from AI queues, assistant results, and digests. Source-listed applicant categories are not proof that a particular company is eligible.

This product uses the Grants.gov API but is not endorsed or certified by the U.S. Department of Health and Human Services.

The ingestion API searches Grants.gov for `posted` opportunities every 12 hours. It fetches full details for new/changed records and refreshes at most 100 due detail records per run (a detail becomes due again after seven days) to limit request volume. A completed full search marks grants no longer returned by the open-opportunity API inactive; an interrupted run does not deactivate records. USAspending assistance awards continue through the existing 12-hour award sync, with award type and assistance-listing fields retained for company-profile evidence. Review the [Grants.gov API terms](https://www.grants.gov/api/terms-conditions) before deploying or redistributing this data.

## Request flow

1. A user signs up/signs in through the configured Microsoft Entra External ID user flow. The Angular UI obtains an access token for the API and sends it as a bearer token.
2. The API validates the token signature, issuer, audience, lifetime, and the `assistant.access` delegated scope.
3. On the first authenticated API request, the API provisions an application user from the trusted token issuer/subject pair. Company access is granted through active memberships in `CompanyProfileUsers`.
4. Regular users can ask general government-contracting questions without a company profile. Company-specific data tools are available only for company profiles to which the user has an active membership. Declared capabilities are the primary match signal when present; linked UEI-derived award evidence is corroborating context. If declared capabilities are absent, matching uses the linked government-award profile.
5. An administrator app role, emitted in the signed `roles` access-token claim, enables the protected administrator company list and selection of any ingested AI company profile. Admin queries remain limited to the selected company's supported stored-procedure data; they do not enable arbitrary database access.

## Microsoft Entra External ID setup

1. In the External Configuration Tenant, create an app registration for the Angular SPA. Add the local and production UI origins as **Single-page application** redirect URIs.
2. Create or use an app registration for the API. Under **Expose an API**, set its Application ID URI and add a delegated `assistant.access` scope. Grant the SPA this delegated permission and grant admin consent as appropriate.
3. Configure `public/app-config.json` with the SPA's client ID, the tenant authority (`https://<tenant-subdomain>.ciamlogin.com/<tenant-id>/v2.0`), and the API scope (`api://<api-app-id>/assistant.access`). Configure the API's `Authentication:Authority` to the same authority and `Authentication:Audience` to the audience actually emitted in access tokens. Before deployment, inspect a token and confirm `iss`, `aud`, and `scp` match these settings.
4. To grant administrator access, define an app role on the API registration with value `admin`, allow the appropriate user/group member type, and assign it only to trusted administrator accounts through the corresponding enterprise application. The resulting signed API access token must contain `"roles": ["admin"]`. Configure `Authentication:AdminRoleClaim` as `roles` and `Authentication:AdminRoleName` as `admin`. The UI's admin flag is for display only; authorization is enforced by the API. Never accept a client-supplied role.

The API provisions users from the trusted token `sub` and `iss` pair and reads available `email`, `emails`, or `preferred_username` claims. This deployment treats a supplied email as verified because its configured External ID flow requires verification during registration and email changes. If you change the identity provider or allow sign-in/account changes through another flow, revisit this assumption before deployment. A user can create a company profile through `POST /api/company-profiles`; SAM UEI is optional and verified when supplied. The creator receives the `Owner` membership. Company access for regular users is always checked against active memberships.

## Logging

The API logs HTTP route templates, status codes, durations, and request identifiers; SQL stored-procedure names, durations, outcomes, and list counts; and external-service status/duration metadata. It does not log authorization headers, SQL parameters, email addresses, questions, response bodies, or email content. Use the request identifier to correlate the HTTP request with application logs.

## Configuration

Supply settings through environment variables, user secrets, or a secret store; do not put credentials in the checked-in settings file:

- `Authentication__Authority` — External ID tenant authority, for example `https://<tenant-subdomain>.ciamlogin.com/<tenant-id>/v2.0`.
- `Authentication__Audience` — exact API access-token audience (`aud`); verify it in a token issued for the API.
- `Authentication__RequiredScope` — required delegated API scope, emitted in the `scp` claim (default `assistant.access`).
- `Authentication__AdminRoleClaim` — signed access-token claim containing the API app role (default `roles`).
- `Authentication__AdminRoleName` — administrator app-role value (default `admin`).

For local development, configure `Authentication:Authority` and `Authentication:Audience` using .NET User Secrets or environment variables. The API intentionally fails startup if either value is missing. Keep `AzureOpenAI:ApiKey` blank in tracked settings and provide its rotated value through a secure configuration provider.
- `ConnectionStrings__DefaultConnection` — connection to the database containing government and AI tables. The ingestion API and AI worker use this same key.
- `AzureOpenAI__Endpoint` — HTTPS Azure OpenAI resource root.
- `AzureOpenAI__ApiKey` — secret from a secure provider.
- `AzureOpenAI__DeploymentName` — deployed chat model supporting tool/function calling.
- `ContractSummaries__ModelVersion` — optional summary model/version label; defaults to `AzureOpenAI__DeploymentName`. Set the same value in the API and worker, and change it when the model behind a deployment changes.
- `SAM_API_KEY` — SAM.gov API key from a secure configuration provider, required to verify UEIs.
- `AzureCommunicationServices__Endpoint` — HTTPS endpoint of an Azure Communication Services resource connected to a verified Email Communication Services domain.
- `EmailDigest__SenderAddress` — sender address authorized on that verified domain.
- `EmailDigest__DailySendHourUtc` — optional daily delivery hour in UTC, 0-23 (default 13).
- `AzureOpenAI__MaxToolCalls` — optional total tool-call cap per request, 1-8 (default 5).
- `Assistant__MaxQuestionCharacters` — maximum question size, 1-4000 (default 4000).
- `Assistant__MaxRowsPerTool` — rows returned per query, 1-30 (default 20). Invalid values fail startup.
- `Assistant__AllowedOrigins__0` — exact browser UI origin (for example `http://localhost:4200` during development). Configure trusted origins only; CORS is not authentication.

Azure OpenAI content filters are controlled by the Azure deployment's content-filter policy. Configure and test the policy in Azure AI Foundry for your intended categories and severity thresholds. The API handles model refusals/content-filter responses with a safe refusal; content filtering supplements, but does not replace, authentication, authorization, input validation, or the database boundary.

## API

`POST /api/assistant/ask` requires a bearer token with the configured API permission. A request without a company ID gets a general procurement answer with no database tools. A regular user's company profile is resolved through active database membership; declared capabilities enable profile-specific scoring even without a linked UEI. Profiles without declared capabilities use their linked AI company profile. An admin can instead select an existing ingested AI company profile using `adminCompanyId`. The API checks the signed admin role claim and verifies the selected company exists before enabling company-data tools.

```json
{
  "companyProfileId": "<company-profile-guid>",
  "question": "Which opportunities best match my company, and why?"
}
```

Response:

```json
{ "answer": "..." }
```

Questions are limited to 4000 characters. The endpoint allows up to 20 requests per authenticated subject per minute. There is no conversation ID or server-side history yet; the UI may present its own turn context, but each API call is evaluated without stored prior turns.

### Contract summaries

Authenticated users can search award-number prefixes with `GET /api/contract-summaries/awards?source=sam&prefix=...`, read an award and summary status with `GET /api/contract-summaries/awards/{source}/{id}`, and explicitly queue generation with `POST /api/contract-summaries/awards/{source}/{id}/request`. The source is `sam` or `usaspending`; IDs are database GUIDs returned by search. Search returns at most 20 results and does not request AI work. USAspending search results can include assistance awards and are labeled unverified; before accepting a request, the API verifies the exact generated/internal ID, award number, and `contract` category with USAspending. Grants, IDVs, missing identifiers, ambiguous raw identifiers, and unverified records are not summarized. The worker verifies again before sending data to the model.

Chat also accepts the explicit commands `/summarize sam <exact award number>` and `/summarize usaspending <exact award number>`. SAM searches use the PIID; if multiple SAM records share a PIID, select the desired record in the Contract awards panel instead of using the command. General questions and ordinary award lookups never queue summaries. Pending results are viewed in the Contract awards panel; repeating a command returns the current cached summary once ready.

The cache is keyed by source and database ID. Its freshness hash covers the bounded source snapshot sent to the model, not ingestion timestamps. Prompt and model version changes also invalidate it. Award facts are displayed separately from the AI narrative, which may contain mistakes and should be checked against the source. Deploy the SQL project or review and apply the [incremental SQL script](../Database/contract-summaries.sql) before deploying the API and worker; do not run both deployment methods for the same change.

### User and company profiles

All of these endpoints require the configured bearer-token scope:

- `GET /api/users/me` — provision or retrieve the signed-in user and list their company profiles.
- `GET /api/company-profiles` and `GET /api/company-profiles/{id}` — list or read profiles available through active memberships.
- `POST /api/company-profiles` — create a profile; `samUei` may be omitted or null.
- `PUT /api/company-profiles/{id}` — update a profile; include `samUei` explicitly, using null to unlink SAM.
- `POST /api/company-profiles/verify-sam` — check a UEI against SAM.gov.
- `GET /api/email-subscriptions/{companyProfileId}` — read the signed-in user's daily digest setting for an accessible company profile.
- `PUT /api/email-subscriptions/{companyProfileId}` with `{ "enabled": true, "includeGrants": true }` or `{ "enabled": false }` — subscribe or unsubscribe. `includeGrants` is optional and defaults to false for existing subscriptions, preserving contract-only delivery. Enabling requires a verified email claim and configured Azure email delivery.
- `POST /api/email-subscriptions/{companyProfileId}/send-now` — immediately submit the signed-in user's enabled digest for an accessible company profile. The recipient is taken from the verified identity; callers cannot supply an email address. A recent successful send or failed attempt returns `409 Conflict` during the existing cooldown.

Daily email digests include up to five current AI-scored opportunity matches for the selected company profile. When the profile has declared capabilities, the digest uses its profile-specific scores; otherwise it uses the linked government-award profile's scores. Grant matches are opt-in per subscription; the recipient is derived from the authenticated user's verified email and cannot be supplied by callers. The background service runs after the configured UTC hour, sends through Azure Communication Services Email using `DefaultAzureCredential`, and records successful sends for daily throttling. Assign the API's managed identity the least-privileged Azure RBAC role that permits Email sending on the Communication Services resource, and connect a verified email domain. Failed sends are logged and retried after the database claim cooldown. The manual send endpoint bypasses the scheduled hour but uses the same atomic claim and cooldown rules, and only targets the authenticated user's subscription. The API host must remain running for the in-process scheduler; for hosting that can sleep or scale to zero, move the scheduled sender to an always-on Azure Functions timer or equivalent scheduler.

The API ignores no client-provided registration flag because the request models do not expose one: `IsSAMRegistered` is derived from the stored SAM verification, and `SamVerificationCurrent` indicates whether that verification is less than 24 hours old. A profile can exist without a SAM link. If it has declared capabilities, it can be used for personalized assistant queries without a UEI; if it has no declared capabilities, a linked `AICompanyProfiles` record is required for matching.

## Available tools and data

The agent may call only these functions:

- `search_opportunities` — current contract and grant opportunities, optionally filtered by `opportunityKind`, with current profile-specific or shared fit scores and AI profiles (`AIOpportunityProfiles`).
- `get_opportunity_details` — detail and score rationale for an opportunity only when the selected profile has a current score for it.
- `get_company_profile` — the selected user's declared profile and any linked government-award evidence, or the selected admin AI company profile.
- `get_agency_recommendations` — recommendations for the selected company's linked AI profile.
- `search_competitors` — observed competitor profiles intersecting the linked AI profile's preferred NAICS (`AICompetitorProfiles`).
- `search_recompetes` — recompete estimates for matching linked AI profile NAICS (`AIContractRecompetes` and contract awards).

Every company-data function is a fixed stored-procedure call with parameterized arguments and bounded row counts. The API resolves the selected company from an active membership for regular users or verifies the selected AI company exists for an Entra administrator with the required app role. The model cannot submit SQL, choose a company ID, access arbitrary tables, or write data. General questions run without database tools and must not be presented as current or company-specific research.
`AIOpportunityEmbeddings` is not currently queried: the table holds vectors but there is no vector search index in this solution. Semantic retrieval should be added with an explicit vector-search component rather than comparing serialized vectors through ad-hoc SQL.

## Database deployment and permissions

Build and publish the SQL project at `C:\Users\vtarn\source\repos\DataIngestionDB\DataIngestion\DataIngestion.sqlproj` before running the API. It contains the application `Users`, `SamEntities`, `CompanyProfiles`, `CompanyProfileUsers`, and `AiEmailSubscriptions` tables plus the `usp_Assistant_*` procedures used for user provisioning, verified SAM links, membership-scoped profile CRUD, AI-profile resolution, email delivery, and the admin-only bounded AI-company catalog. The `Opportunities` table identifies source system and opportunity kind; `GrantsGovOpportunityDetails` stores Grants.gov eligibility, funding, assistance listings, and source payloads. Grant records reuse the AI opportunity-profile and scoring tables. The profile-specific scoring deployment adds `CompanyProfileOpportunityScores`, its pending/upsert procedures, `usp_Assistant_GetUserCompanyProfile`, and updates assistant opportunity search/details and digest procedures. Deploy the full SQL project, including the grant ingestion procedures, grant-aware queue/search procedures, and the subscription `IncludeGrants` column, before enabling grant ingestion or email preferences. The two admin catalog procedures are maintained in that separate SQL project and must be deployed before enabling administrator access. Deploy the dacpac through your normal database release process. Existing `AssistantUserCompanyAccess` objects remain for compatibility but are no longer used by this self-service flow.

Use a dedicated SQL identity for the API. Grant `EXECUTE` only on the `usp_Assistant_*` procedures required by this API and the minimum table permissions needed by the existing assistant data access; do not grant unrestricted write access. Use TLS to SQL Server and the AI endpoint. The API should run behind HTTPS, and production should use a managed identity or secret store for database, SAM.gov, and Azure OpenAI credentials where supported.

## Local run

Set the required environment variables, deploy the SQL changes, and run:

```powershell
dotnet run --project .\GovernmentDataAssistant.Api\GovernmentDataAssistant.Api.csproj
```
