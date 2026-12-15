import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { RuntimeConfig } from './app/runtime-config';

async function startApplication(): Promise<void> {
  const response = await fetch('/app-config.json', { cache: 'no-store' });
  if (!response.ok) {
    throw new Error(`Could not load the public application configuration (HTTP ${response.status}).`);
  }

  const config: unknown = await response.json();
  if (!isRuntimeConfig(config)) {
    throw new Error('public/app-config.json does not contain valid API and identity settings.');
  }

  window.governmentDataAssistantConfig = config;
  await bootstrapApplication(App, appConfig);
}

function isRuntimeConfig(value: unknown): value is RuntimeConfig {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const config = value as Partial<RuntimeConfig>;
  const {
    apiBaseUrl,
    identityClientId,
    authority,
    apiScope,
    graphUserReadWriteScope,
    contactEmail,
    companyWebsite,
  } = config;
  if ([apiBaseUrl, identityClientId, authority, apiScope]
    .some(field => typeof field !== 'string' || field.trim().length === 0)) {
    return false;
  }

  if (typeof apiBaseUrl !== 'string' || typeof authority !== 'string'
    || (graphUserReadWriteScope !== undefined && typeof graphUserReadWriteScope !== 'string')
    || (contactEmail !== undefined && typeof contactEmail !== 'string')
    || (companyWebsite !== undefined && typeof companyWebsite !== 'string')) {
    return false;
  }

  try {
    const apiUrl = new URL(apiBaseUrl);
    const localHttpApi = apiUrl.protocol === 'http:' && apiUrl.hostname === 'localhost';
    const authorityUrl = new URL(authority);
    if (authorityUrl.protocol !== 'https:') {
      return false;
    }

    if (companyWebsite) {
      const websiteUrl = new URL(companyWebsite);
      if (websiteUrl.protocol !== 'https:') {
        return false;
      }
    }

    return apiUrl.protocol === 'https:' || localHttpApi;
  } catch {
    return false;
  }
}

startApplication().catch(error => {
  console.error('Government Data Assistant UI failed to start.', error);
  document.body.innerHTML = '<main style="font-family: sans-serif; margin: 3rem auto; max-width: 42rem"><h1>Application configuration error</h1><p>Check that public/app-config.json exists and contains valid settings, then reload the page.</p></main>';
});
