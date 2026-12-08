# Government Data Assistant API

A separate authenticated API for asking questions about government opportunities and the AI enrichment produced by `GovernmentDataAiWorker`. It does not change or invoke the ingestion service or AI worker, and it does not persist conversation history. Each request is independent and queries current database results through allowlisted, read-only stored procedures.

## Request flow

1. A user signs up/signs in through Microsoft Entra External ID. The UI obtains an access token for this API and sends it as a bearer token.
2. The API validates token signature, issuer, audience, lifetime, and the delegated `assistant.access` scope.
3. The API maps the trusted token issuer/subject pair to one company through `AssistantUserCompanyAccess`. Users without an active mapping are denied.
4. Azure OpenAI chooses among the API's fixed functions. The API validates every argument and runs only the corresponding stored procedure. Company scope always comes from the server-side identity mapping, never from the question or model arguments.
5. Azure OpenAI formulates an answer from those results. No conversation or tool history is saved between requests.

## Entra External ID setup

Create an External ID tenant and register:

- A single-page or web client application for the UI, with the appropriate redirect URIs.
- An API application that exposes a delegated scope named `assistant.access` (for example, `api://<api-app-client-id>/assistant.access`). Authorize the UI application for that scope.

Configure the UI to use the External ID sign-up/sign-in user flow and request the API scope. Configure the API's authority as the tenant's HTTPS OpenID Connect authority, such as `https://<tenant-subdomain>.ciamlogin.com/<tenant-id>/v2.0`, and its audience as the API application's client ID expected by the access token. Verify the actual `iss`, `aud`, and `scp` claims in a development access token before deployment; token issuance settings must match these API values. The API rejects tokens lacking the `assistant.access` delegated scope.

A successful Entra sign-in is necessary but does not itself grant access to company data. After registration, an administrator must associate the user's exact `iss` and `sub` claims with an existing `AICompanyProfiles.CompanyId` in `dbo.AssistantUserCompanyAccess`. Insert that mapping through a controlled administrative process, not from a user-supplied company ID or self-editable profile field. Set `IsActive = 0` to revoke the mapping. The lookup also requires a corresponding company profile.

## Configuration

Supply settings through environment variables, user secrets, or a secret store; do not put credentials in the checked-in settings file:

- `Authentication__Authority` — HTTPS External ID authority.
- `Authentication__Audience` — API application/client ID expected in access-token `aud`.
- `Authentication__RequiredScope` — delegated scope; defaults to `assistant.access`.
- `ConnectionStrings__DefaultConnection` — connection to the database containing government and AI tables. The ingestion API and AI worker use this same key.
- `AzureOpenAI__Endpoint` — HTTPS Azure OpenAI resource root.
- `AzureOpenAI__ApiKey` — secret from a secure provider.
- `AzureOpenAI__DeploymentName` — deployed chat model supporting tool/function calling.
- `AzureOpenAI__MaxToolCalls` — optional total tool-call cap per request, 1-8 (default 5).
- `Assistant__MaxQuestionCharacters` — maximum question size, 1-4000 (default 4000).
- `Assistant__MaxRowsPerTool` — rows returned per query, 1-30 (default 20). Invalid values fail startup.
- `Assistant__AllowedOrigins__0` — optional browser UI origin. Configure only exact trusted origins; CORS is not authentication.

Azure OpenAI content filters are controlled by the Azure deployment's content-filter policy. Configure and test the policy in Azure AI Foundry for your intended categories and severity thresholds. The API handles model refusals/content-filter responses with a safe refusal; content filtering supplements, but does not replace, authentication, authorization, input validation, or the database boundary.

## API

`POST /api/assistant/ask` requires a bearer token with the configured scope.

```json
{ "question": "Which opportunities best match my company, and why?" }
```

Response:

```json
{ "answer": "..." }
```

Questions are limited to 4000 characters. The endpoint allows up to 20 requests per authenticated subject per minute. There is no conversation ID or server-side history yet; the UI may present its own turn context, but each API call is evaluated without stored prior turns.

## Available tools and data

The agent may call only these functions:

- `search_opportunities` — opportunities, fit scores (`AIOpportunityScores`), and opportunity profiles (`AIOpportunityProfiles`), scoped to the user's mapped company.
- `get_opportunity_details` — detail and score rationale for an opportunity only when that company has a score for it.
- `get_company_profile` — the user's mapped `AICompanyProfiles` row.
- `get_agency_recommendations` — the mapped company's `AIAgencyRecommendations`.
- `search_competitors` — observed competitor profiles intersecting the company's preferred NAICS (`AICompetitorProfiles`).
- `search_recompetes` — recompete estimates for matching company NAICS (`AIContractRecompetes` and contract awards).

Every function is a fixed stored-procedure call with parameterized arguments, bounded row counts, and company scoping enforced in SQL. The API requires the model to make at least one approved data lookup before answering any non-filtered request. The model cannot submit SQL, choose a company ID, access arbitrary tables, or write data. `AIOpportunityEmbeddings` is not currently queried: the table holds vectors but there is no vector search index in this solution. Semantic retrieval should be added with an explicit vector-search component rather than comparing serialized vectors through ad-hoc SQL.

## Database deployment and permissions

Build and publish the existing SQL project at `C:\Users\vtarn\source\repos\DataInjectionDB\DataInjection\DataInjection.sqlproj` before running the API. This change adds the `AssistantUserCompanyAccess` mapping table and the `usp_Assistant_*` read procedures. Deploy the dacpac through your normal database release process, then insert administrator-approved user/company mappings.

Use a dedicated SQL identity for the API. Grant `EXECUTE` only on the `usp_Assistant_*` procedures required by this API; do not grant writes or unrestricted table access. Grant database administrators a separate controlled path to manage user/company mappings. Use TLS to SQL Server and the AI endpoint. The API should run behind HTTPS, and production should use a managed identity or secret store for its database and Azure OpenAI credentials where supported.

## Local run

Set the required environment variables, deploy the SQL changes, and run:

```powershell
dotnet run --project .\GovernmentDataAssistant.Api\GovernmentDataAssistant.Api.csproj
```
