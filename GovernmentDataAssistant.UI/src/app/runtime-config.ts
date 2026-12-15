export interface RuntimeConfig {
  apiBaseUrl: string;
  identityClientId: string;
  authority: string;
  apiScope: string;
  graphUserReadWriteScope?: string;
  contactEmail?: string;
  companyWebsite?: string;
}

declare global {
  interface Window {
    governmentDataAssistantConfig: RuntimeConfig;
  }
}

export function isIdentityConfigured(config: RuntimeConfig): boolean {
  return [config.identityClientId, config.authority, config.apiScope]
    .every(value => value.trim().length > 0 && !value.includes('<'));
}
