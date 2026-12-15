import { Injectable } from '@angular/core';
import {
  AccountInfo,
  BrowserCacheLocation,
  InteractionRequiredAuthError,
  PublicClientApplication,
} from '@azure/msal-browser';
import { isIdentityConfigured } from './runtime-config';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private client?: PublicClientApplication;
  private initialization?: Promise<void>;
  private idTokenHint?: string;

  get account(): AccountInfo | null {
    return this.client?.getActiveAccount() ?? null;
  }

  get isConfigured(): boolean {
    return isIdentityConfigured(window.governmentDataAssistantConfig);
  }

  initialize(): Promise<void> {
    this.initialization ??= this.initializeClient();
    return this.initialization;
  }

  async signIn(): Promise<void> {
    await this.initialize();
    if (!this.client) {
      throw new Error('Set the SPA client ID, Entra authority, and API scope in public/app-config.json first.');
    }

    await this.client.loginRedirect({
      scopes: [window.governmentDataAssistantConfig.apiScope],
      prompt: 'select_account',
    });
  }

  async signUp(): Promise<void> {
    await this.initialize();
    if (!this.client) {
      throw new Error('Set the SPA client ID, Entra authority, and API scope in public/app-config.json first.');
    }

    await this.client.loginRedirect({
      scopes: [window.governmentDataAssistantConfig.apiScope],
      prompt: 'create',
    });
  }

  async signOut(): Promise<void> {
    await this.initialize();
    if (this.client && this.account) {
      await this.client.logoutRedirect({
        account: this.account,
        idTokenHint: this.idTokenHint,
        postLogoutRedirectUri: window.location.origin,
      });
    }
  }

  async getApiAccessToken(): Promise<string> {
    await this.initialize();
    const account = this.account;
    if (!this.client || !account) {
      throw new Error('Sign in before calling the Government Data Assistant API.');
    }

    try {
      const result = await this.client.acquireTokenSilent({
        account,
        scopes: [window.governmentDataAssistantConfig.apiScope],
      });
      if (result.idToken) {
        this.idTokenHint = result.idToken;
      }
      return result.accessToken;
    } catch (error) {
      if (error instanceof InteractionRequiredAuthError) {
        await this.client.acquireTokenRedirect({
          account,
          scopes: [window.governmentDataAssistantConfig.apiScope],
        });
        throw new Error('Additional sign-in is required. Complete the identity-provider prompt and try again.');
      }

      throw error;
    }
  }

  async getGraphAccessToken(account: AccountInfo): Promise<string> {
    await this.initialize();
    const config = window.governmentDataAssistantConfig;
    const scope = config.graphUserReadWriteScope?.trim();
    if (!scope) {
      throw new Error('Configure the Microsoft Graph User.ReadWrite delegated scope to edit your account name.');
    }

    if (!this.client) {
      throw new Error('Sign in before editing your account name.');
    }

    this.client.setActiveAccount(account);
    try {
      const result = await this.client.acquireTokenSilent({ account, scopes: [scope] });
      if (result.idToken) {
        this.idTokenHint = result.idToken;
      }
      return result.accessToken;
    } catch (error) {
      if (error instanceof InteractionRequiredAuthError) {
        throw new Error(
          'Microsoft Graph User.ReadWrite must be consented for this app before your name can be updated silently. Ask an Entra administrator to grant consent, then sign out and back in.',
          { cause: error },
        );
      }

      throw error;
    }
  }

  private async initializeClient(): Promise<void> {
    const config = window.governmentDataAssistantConfig;
    if (!isIdentityConfigured(config)) {
      return;
    }

    const authorityUrl = new URL(config.authority);
    this.client = new PublicClientApplication({
      auth: {
        authority: config.authority,
        clientId: config.identityClientId,
        knownAuthorities: [authorityUrl.hostname],
        postLogoutRedirectUri: window.location.origin,
        redirectUri: window.location.origin,
      },
      cache: {
        cacheLocation: BrowserCacheLocation.SessionStorage,
      },
    });

    await this.client.initialize();
    const result = await this.client.handleRedirectPromise();
    if (result?.account) {
      if (result.idToken) {
        this.idTokenHint = result.idToken;
      }
      this.client.setActiveAccount(result.account);
      return;
    }

    const accounts = this.client.getAllAccounts();
    if (accounts.length > 0) {
      this.client.setActiveAccount(accounts[0]);
    }
  }
}
