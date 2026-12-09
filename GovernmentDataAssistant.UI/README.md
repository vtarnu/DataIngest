# Government Data Assistant UI

Angular and TypeScript single-page application for Entra External ID sign-in, user-owned company profiles, daily AI opportunity email preferences, and the assistant API.

## Run locally

1. Install Node.js 24.15 or later from an Angular-supported LTS release line, plus npm.
2. Edit `public/app-config.json` with the Entra SPA application client ID, the same HTTPS authority configured in `GovernmentDataAssistant.Api`, the delegated `assistant.access` scope, and the API URL. These are public client settings, not secrets.
3. In the Entra External ID app registration, add `http://localhost:4200` as a SPA redirect URI and allow it to request the API's delegated `assistant.access` scope. Configure the sign-up/sign-in user flow as the app's authority, and ensure the API access token includes the user's email and an `email_verified=true` claim for digest subscription.
4. Configure the API's `Assistant__AllowedOrigins__0` as `http://localhost:4200` and start the API. Its local HTTPS URL defaults to `https://localhost:58870`.
5. From this directory run `npm install`, then `npm start`; open `http://localhost:4200`.

The sign-in/sign-up button redirects to the configured Entra user flow. The UI obtains the API access token with MSAL Browser and sends it only in the `Authorization: Bearer` header. The API creates the application user from the trusted token claims; the company-profile creation request never accepts a user ID.

## Features

- Create company profiles tied to the signed-in user; SAM UEI is optional and is verified by the API when supplied.
- View company profile details and choose among profiles the user can access.
- Opt in or out of a daily AI-scored opportunity digest for each profile. The recipient is the user's verified identity-provider email.
- Ask questions about a selected company after its AI company profile has been linked by the backend.

The public Nicera Software overview is shown on the app's sign-in page and workspace. Set `contactEmail` and `companyWebsite` in `public/app-config.json` to publish Nicera's real contact details; leave either empty to omit that link.

Daily email sending also requires Azure Communication Services Email configured on the backend, a connected verified sender domain, and the API's managed identity assigned the least-privileged Email sending role. See the API README for backend configuration and SQL deployment.
