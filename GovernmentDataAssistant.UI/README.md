# Government Data Assistant UI

Angular and TypeScript single-page application for Entra External ID sign-in, user-owned company profiles, contract and grant opportunity matching, daily AI opportunity email preferences, and the assistant API.

## Run locally

1. Install Node.js 24.15 or later from an Angular-supported LTS release line, plus npm.
2. Edit `public/app-config.json` with the Entra External ID SPA client ID, HTTPS authority, API delegated scope, API URL, and `graphUserReadWriteScope` set to `User.ReadWrite`. These are public client settings, not secrets.
3. In the External Configuration Tenant, configure a sign-up/sign-in user flow that verifies email during registration and email changes, and add each exact UI origin (including scheme, host, and port) as a **Single-page application redirect URI** on the SPA registration. This includes `http://localhost:4200` locally and the production UI origin. MSAL uses `window.location.origin` as the post-logout redirect URI too; if that URI is not registered, Entra remains on its signed-out confirmation page instead of returning to the UI. Grant the SPA the API's `assistant.access` delegated permission and Microsoft Graph's `User.ReadWrite` delegated permission (for the signed-in user's own profile), then grant admin consent before using the profile editor so the Graph token can be acquired silently. The API trusts an email claim from this configured flow as verified; revisit that assumption if you change identity providers or flows.
4. Configure the API's `Assistant__AllowedOrigins__0` as `http://localhost:4200` and its Entra authority and API audience to match the tenant and API registration. Start the API at `https://localhost:58870`.
5. From this directory run `npm install`, then `npm start`; open `http://localhost:4200`.

The sign-in and sign-up buttons redirect to the configured Entra External ID user flow. The UI obtains an API access token with MSAL Browser and sends it only in the `Authorization: Bearer` header. The API creates the application user from trusted token claims; company-profile requests never accept a user ID. Administrator access is determined and enforced by the API from the signed `roles` access-token claim; configure and assign the administrator app role in the API app registration.

## Features

- Create company profiles tied to the signed-in user and edit profile details as an owner; a verified SAM UEI and either NAICS or capabilities are required.
- View company profile details and choose among profiles the user can access.
- Request or retry analysis for an accessible company profile and view its request status.
- Edit the signed-in user's display, first, and last name on their Entra External ID profile using Microsoft Graph delegated access.
- Opt in or out of emails for completed requested analyses, at most once daily, and separately opt into grant matches. The recipient is the user's verified identity-provider email.
- Ask general government-contracting questions without a company profile.
- Search open opportunity facts without an AI request; show available scores and their status separately.
- Search SAM.gov and USAspending award numbers, view source facts, and explicitly request a cached AI summary. USAspending results are verified as contracts on request; grants and unverified awards cannot be summarized. The assistant also supports `/summarize sam <award number>` and `/summarize usaspending <award number>`.
- Entra administrator-role users can select an ingested AI company profile; regular users remain scoped to their active company memberships.

The public Nicera Software overview is shown on the app's sign-in page and workspace. Set `contactEmail` and `companyWebsite` in `public/app-config.json` to publish Nicera's real contact details; leave either empty to omit that link.

Daily email sending also requires Azure Communication Services Email configured on the backend, a connected verified sender domain, and the API's managed identity assigned the least-privileged Email sending role. See the API README for backend configuration and SQL deployment.

This product uses the Grants.gov API but is not endorsed or certified by the U.S. Department of Health and Human Services.
