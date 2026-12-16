import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  AdminCompanySummary,
  AssistantAnswer,
  CompanyProfile,
  CreateCompanyProfileRequest,
  EmailSubscription,
  UpdateCompanyProfileRequest,
  UserSummary,
} from './models';
import { AuthService } from './auth.service';
import { RuntimeConfig } from './runtime-config';

@Injectable({ providedIn: 'root' })
export class AssistantApiService {
  private readonly config: RuntimeConfig = window.governmentDataAssistantConfig;

  constructor(
    private readonly http: HttpClient,
    private readonly auth: AuthService,
  ) {}

  async getCurrentUser(): Promise<UserSummary> {
    return firstValueFrom(this.http.get<UserSummary>(this.url('/api/users/me'), await this.options()));
  }

  async getAdminCompanies(searchText?: string): Promise<AdminCompanySummary[]> {
    const query = searchText ? `?query=${encodeURIComponent(searchText)}` : '';
    return firstValueFrom(this.http.get<AdminCompanySummary[]>(
      this.url(`/api/admin/companies${query}`),
      await this.options(),
    ));
  }

  async createCompanyProfile(request: CreateCompanyProfileRequest): Promise<CompanyProfile> {
    return firstValueFrom(this.http.post<CompanyProfile>(
      this.url('/api/company-profiles'),
      request,
      await this.options(),
    ));
  }

  async updateCompanyProfile(
    companyProfileId: string,
    request: UpdateCompanyProfileRequest,
  ): Promise<CompanyProfile> {
    return firstValueFrom(this.http.put<CompanyProfile>(
      this.url(`/api/company-profiles/${encodeURIComponent(companyProfileId)}`),
      request,
      await this.options(),
    ));
  }

  async getEmailSubscription(companyProfileId: string): Promise<EmailSubscription> {
    return firstValueFrom(this.http.get<EmailSubscription>(
      this.url(`/api/email-subscriptions/${encodeURIComponent(companyProfileId)}`),
      await this.options(),
    ));
  }

  async setEmailSubscription(
    companyProfileId: string,
    enabled: boolean,
    includeGrants: boolean,
  ): Promise<EmailSubscription> {
    return firstValueFrom(this.http.put<EmailSubscription>(
      this.url(`/api/email-subscriptions/${encodeURIComponent(companyProfileId)}`),
      { enabled, includeGrants },
      await this.options(),
    ));
  }

  async ask(
    question: string,
    companyProfileId?: string,
    adminCompanyId?: string,
  ): Promise<AssistantAnswer> {
    return firstValueFrom(this.http.post<AssistantAnswer>(
      this.url('/api/assistant/ask'),
      { question, companyProfileId, adminCompanyId },
      await this.options(),
    ));
  }

  private async options(): Promise<{ headers: HttpHeaders }> {
    const token = await this.auth.getApiAccessToken();
    return { headers: new HttpHeaders({ Authorization: `Bearer ${token}` }) };
  }

  private url(path: string): string {
    return `${this.config.apiBaseUrl.replace(/\/$/, '')}${path}`;
  }
}
