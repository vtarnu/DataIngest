# Government Data Assistant API

A separate authenticated API for asking questions about government opportunities and the AI enrichment produced by `GovernmentDataAiWorker`. It does not change or invoke the ingestion service or AI worker, and it does not persist conversation history. Each request is independent and queries current database results through allowlisted, read-only stored procedures.

## Request flow

1. A user signs up/signs in through Microsoft Entra External ID. The UI obtains an access token for this API and sends it as a bearer token.
2. The API validates token signature, issuer, audience, lifetime, and the delegated `assistant.access` scope.
3. The API provisions an application user from the trusted token issuer/subject pair. Company access is granted through active memberships in `CompanyProfileUsers`.
4. Azure OpenAI chooses among the API's fixed functions. The API validates every argument and runs only the corresponding stored procedure. Company scope comes from the authenticated user's selected, authorized company profile—not from the question or model arguments.
5. Azure OpenAI formulates an answer from those results. No conversation or tool history is saved between requests.

## Entra External ID setup

Create an External ID tenant and register:

- A single-page or web client application for the UI, with the appropriate redirect URIs.
- An API application that exposes a delegated scope named `assistant.access` (for example, `api://<api-app-client-id>/assistant.access`). Authorize the UI application for that scope.

Configure the UI to use the External ID sign-up/sign-in user flow and request the API scope. Configure the API's authority as the tenant's HTTPS OpenID Connect authority, such as `https://<tenant-subdomain>.ciamlogin.com/<tenant-id>/v2.0`, and its audience as the API application's client ID expected by the access token. Verify the actual `iss`, `aud`, and `scp` claims in a development access token before deployment; token issuance settings must match these API values. The API rejects tokens lacking the `assistant.access` delegated scope.

On the user's first authenticated API request, the API creates or updates the application user using the trusted `iss` and `sub` claims and available email claims. Configure Entra External ID to include the user's email and an `email_verified=true` claim in the API access token if users should be able to subscribe to email digests. The identity provider remains responsible for passwords and sign-in. A user can create a company profile through `POST /api/company-profiles`; a SAM UEI is optional. When supplied, the API verifies it against SAM.gov before accepting the link. The creator receives the `Owner` membership. Company access is checked against active memberships; a SAM registration does not by itself prove that the user is authorized to represent that company, so production deployments should add an ownership-claim or administrative approval workflow before enabling unrestricted self-service SAM linking.

## Configuration

Supply settings through environment variables, user secrets, or a secret store; do not put credentials in the checked-in settings file:

- `Authentication__Authority` — HTTPS External ID authority.
- `Authentication__Audience` — API application/client ID expected in access-token `aud`.
- `Authentication__RequiredScope` — delegated scope; defaults to `assistant.access`.
- `ConnectionStrings__DefaultConnection` — connection to the database containing government and AI tables. The ingestion API and AI worker use this same key.
- `AzureOpenAI__Endpoint` — HTTPS Azure OpenAI resource root.
- `AzureOpenAI__ApiKey` — secret from a secure provider.
- `AzureOpenAI__DeploymentName` — deployed chat model supporting tool/function calling.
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

`POST /api/assistant/ask` requires a bearer token with the configured scope.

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

### User and company profiles

All of these endpoints require the configured bearer-token scope:

- `GET /api/users/me` — provision or retrieve the signed-in user and list their company profiles.
- `GET /api/company-profiles` and `GET /api/company-profiles/{id}` — list or read profiles available through active memberships.
- `POST /api/company-profiles` — create a profile; `samUei` may be omitted or null.
- `PUT /api/company-profiles/{id}` — update a profile; include `samUei` explicitly, using null to unlink SAM.
- `POST /api/company-profiles/verify-sam` — check a UEI against SAM.gov.
- `GET /api/email-subscriptions/{companyProfileId}` — read the signed-in user's daily digest setting for an accessible company profile.
- `PUT /api/email-subscriptions/{companyProfileId}` with `{ "enabled": true }` or `{ "enabled": false }` — subscribe or unsubscribe. Enabling requires a verified email claim and configured Azure email delivery.

Daily email digests include up to five current AI-scored opportunity matches for the selected company profile. The API derives the recipient from the authenticated user's verified email; callers cannot provide a recipient address. The background service runs after the configured UTC hour, sends through Azure Communication Services Email using `DefaultAzureCredential`, and records successful sends for daily throttling. Assign the API's managed identity the least-privileged Azure RBAC role that permits Email sending on the Communication Services resource, and connect a verified email domain. Failed sends are logged and retried after the database claim cooldown. The API host must remain running for the in-process scheduler; for hosting that can sleep or scale to zero, move the scheduled sender to an always-on Azure Functions timer or equivalent scheduler.

The API ignores no client-provided registration flag because the request models do not expose one: `IsSAMRegistered` is derived from the stored SAM verification, and `SamVerificationCurrent` indicates whether that verification is less than 24 hours old. A profile can exist without a SAM link. It can be used for personalized assistant queries only after it has a corresponding `AICompanyProfiles` record (matched by UEI); until then the assistant reports that the profile is not ready for scored queries.

## Available tools and data

The agent may call only these functions:

- `search_opportunities` — opportunities, fit scores (`AIOpportunityScores`), and opportunity profiles (`AIOpportunityProfiles`), scoped to the selected company's linked AI profile.
- `get_opportunity_details` — detail and score rationale for an opportunity only when the linked AI profile has a score for it.
- `get_company_profile` — the selected company's linked `AICompanyProfiles` row.
- `get_agency_recommendations` — recommendations for the selected company's linked AI profile.
- `search_competitors` — observed competitor profiles intersecting the linked AI profile's preferred NAICS (`AICompetitorProfiles`).
- `search_recompetes` — recompete estimates for matching linked AI profile NAICS (`AIContractRecompetes` and contract awards).

Every function is a fixed stored-procedure call with parameterized arguments, bounded row counts, and company scoping enforced in SQL. The API requires the model to make at least one approved data lookup before answering any non-filtered request. The model cannot submit SQL, choose a company ID, access arbitrary tables, or write data. `AIOpportunityEmbeddings` is not currently queried: the table holds vectors but there is no vector search index in this solution. Semantic retrieval should be added with an explicit vector-search component rather than comparing serialized vectors through ad-hoc SQL.

## Database deployment and permissions

Build and publish the SQL project at `C:\Users\vtarn\source\repos\DataInjectionDB\DataInjection\DataInjection.sqlproj` before running the API. It contains the application `Users`, `SamEntities`, `CompanyProfiles`, `CompanyProfileUsers`, and `AiEmailSubscriptions` tables plus the `usp_Assistant_*` procedures used for user provisioning, verified SAM links, membership-scoped profile CRUD, AI-profile resolution, and email delivery. Deploy the dacpac through your normal database release process. Existing `AssistantUserCompanyAccess` objects remain for compatibility but are no longer used by this self-service flow.

Use a dedicated SQL identity for the API. Grant `EXECUTE` only on the `usp_Assistant_*` procedures required by this API and the minimum table permissions needed by the existing assistant data access; do not grant unrestricted write access. Use TLS to SQL Server and the AI endpoint. The API should run behind HTTPS, and production should use a managed identity or secret store for database, SAM.gov, and Azure OpenAI credentials where supported.

## Local run

Set the required environment variables, deploy the SQL changes, and run:

```powershell
dotnet run --project .\GovernmentDataAssistant.Api\GovernmentDataAssistant.Api.csproj
```
