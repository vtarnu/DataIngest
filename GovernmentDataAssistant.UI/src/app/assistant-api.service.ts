import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  AdminCompanySummary,
  AssistantAnswer,
  AwardSearchResult,
  AwardSource,
  ContractAward,
  CompanyAnalysis,
  CompanyProfile,
  CreateCompanyProfileRequest,
  EmailSubscription,
  OpportunitySearchResult,
  RecompeteState,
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

  async getCompanyAnalysis(companyProfileId: string): Promise<CompanyAnalysis> {
    return firstValueFrom(this.http.get<CompanyAnalysis>(
      this.url(`/api/company-profiles/${encodeURIComponent(companyProfileId)}/analysis`),
      await this.options(),
    ));
  }

  async requestCompanyAnalysis(companyProfileId: string): Promise<void> {
    await firstValueFrom(this.http.post(
      this.url(`/api/company-profiles/${encodeURIComponent(companyProfileId)}/analysis`),
      null,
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

  async searchOpportunities(companyProfileId: string, query: string): Promise<OpportunitySearchResult[]> {
    const parameters = new URLSearchParams({ companyProfileId, query });
    return firstValueFrom(this.http.get<OpportunitySearchResult[]>(
      this.url(`/api/opportunities?${parameters.toString()}`),
      await this.options(),
    ));
  }

  async searchAwards(source: AwardSource, prefix: string): Promise<AwardSearchResult[]> {
    return firstValueFrom(this.http.get<AwardSearchResult[]>(
      this.url(`/api/contract-summaries/awards?source=${encodeURIComponent(source)}&prefix=${encodeURIComponent(prefix)}`),
      await this.options(),
    ));
  }

  async getContractAward(source: AwardSource, id: string): Promise<ContractAward> {
    return firstValueFrom(this.http.get<ContractAward>(
      this.url(`/api/contract-summaries/awards/${encodeURIComponent(source)}/${encodeURIComponent(id)}`),
      await this.options(),
    ));
  }

  async requestContractSummary(source: AwardSource, id: string): Promise<void> {
    await firstValueFrom(this.http.post(
      this.url(`/api/contract-summaries/awards/${encodeURIComponent(source)}/${encodeURIComponent(id)}/request`),
      null,
      await this.options(),
    ));
  }

  async getContractRecompete(id: string): Promise<RecompeteState> {
    return firstValueFrom(this.http.get<RecompeteState>(
      this.url(`/api/contract-recompetes/awards/sam/${encodeURIComponent(id)}`),
      await this.options(),
    ));
  }

  async requestContractRecompete(id: string): Promise<void> {
    await firstValueFrom(this.http.post(
      this.url(`/api/contract-recompetes/awards/sam/${encodeURIComponent(id)}/request`),
      null,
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
