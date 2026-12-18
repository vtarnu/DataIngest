import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, OnDestroy, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountInfo } from '@azure/msal-browser';
import { AssistantApiService } from './assistant-api.service';
import { AuthService } from './auth.service';
import { IdentityProfileService } from './identity-profile.service';
import {
  AdminCompanySummary,
  AwardSearchResult,
  AwardSource,
  ContractAward,
  CompanyAnalysis,
  CompanyProfile,
  CreateCompanyProfileRequest,
  EmailSubscription,
  OpportunitySearchResult,
  RecompeteState,
  UpdateIdentityProfileRequest,
  UpdateCompanyProfileRequest,
  UserSummary,
} from './models';

@Component({
  imports: [CommonModule, FormsModule],
  selector: 'app-dashboard',
  styleUrl: './dashboard.scss',
  templateUrl: './dashboard.html',
})
export class Dashboard implements OnInit, OnDestroy {
  account: AccountInfo | null = null;
  accountNameOverride: string | null = null;
  accountSurnameOverride: string | null = null;
  accountDisplayNameOverride: string | null = null;
  user: UserSummary | null = null;
  adminCompanies: AdminCompanySummary[] = [];
  adminCompanySearch = '';
  selectedAdminCompanyId = '';
  selectedProfileId = '';
  subscription: EmailSubscription | null = null;
  analysis: CompanyAnalysis | null = null;
  analysisError = '';
  isRequestingAnalysis = false;
  profileForm: CreateCompanyProfileRequest = this.emptyProfileForm();
  editProfileForm: UpdateCompanyProfileRequest = this.emptyProfileForm();
  accountNameForm: UpdateIdentityProfileRequest = { displayName: '', givenName: '', surname: '' };
  question = '';
  answer = '';
  message = '';
  errorMessage = '';
  isLoading = true;
  isSavingProfile = false;
  isEditingProfile = false;
  isUpdatingProfile = false;
  isEditingAccountName = false;
  isUpdatingAccountName = false;
  isUpdatingSubscription = false;
  isCheckingAssistantStatus = false;
  isAsking = false;
  opportunityQuery = '';
  opportunityResults: OpportunitySearchResult[] = [];
  opportunitySearchPerformed = false;
  opportunityError = '';
  isSearchingOpportunities = false;
  private opportunityRequestVersion = 0;
  awardSource: AwardSource = 'sam';
  awardPrefix = '';
  awardResults: AwardSearchResult[] = [];
  selectedAward: ContractAward | null = null;
  awardError = '';
  awardSearchPerformed = false;
  isSearchingAwards = false;
  isLoadingAward = false;
  isRequestingSummary = false;
  isRequestingRecompete = false;
  recompete: RecompeteState | null = null;
  recompeteError = '';
  summaryPollingStopped = false;
  private awardRequestVersion = 0;
  private summaryPollTimer: ReturnType<typeof setTimeout> | null = null;
  private analysisPollTimer: ReturnType<typeof setTimeout> | null = null;
  private analysisRequestVersion = 0;
  private subscriptionRequestVersion = 0;
  private destroyed = false;

  constructor(
    readonly auth: AuthService,
    private readonly api: AssistantApiService,
    private readonly identityProfile: IdentityProfileService,
    private readonly changeDetector: ChangeDetectorRef,
  ) {}

  get identityConfigured(): boolean {
    return this.auth.isConfigured;
  }

  get accountLabel(): string | null {
    const claims = this.account?.idTokenClaims;
    const displayName = this.accountDisplayNameOverride
      || (typeof claims?.['name'] === 'string' ? claims['name'] : '')
      || this.account?.name
      || '';
    if (displayName.trim()) {
      return displayName.trim();
    }

    const givenName = this.accountNameOverride
      || (typeof claims?.['given_name'] === 'string' ? claims['given_name'] : '');
    if (givenName.trim()) {
      return givenName.trim();
    }

    const surname = this.accountSurnameOverride
      || (typeof claims?.['family_name'] === 'string' ? claims['family_name'] : '');
    if (surname.trim()) {
      return surname.trim();
    }

    return this.user?.email ?? this.account?.username ?? null;
  }

  get profiles(): CompanyProfile[] {
    return this.user?.companyProfiles ?? [];
  }

  get selectedProfile(): CompanyProfile | undefined {
    return this.profiles.find(profile => profile.id === this.selectedProfileId);
  }

  hasMatchingCriteria(profile: CreateCompanyProfileRequest | UpdateCompanyProfileRequest): boolean {
    return !!(profile.primaryNAICS?.trim() || profile.capabilities?.trim());
  }

  async ngOnInit(): Promise<void> {
    try {
      await this.auth.initialize();
      this.account = this.auth.account;
      if (this.account) {
        await this.loadDashboard();
      }

    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isLoading = false;
      this.changeDetector.markForCheck();
    }
  }

  ngOnDestroy(): void {
    this.destroyed = true;
    this.subscriptionRequestVersion++;
    this.stopSummaryPolling();
    this.stopAnalysisPolling();
  }

  async searchOpportunities(): Promise<void> {
    const profileId = this.selectedProfileId;
    if (!profileId) return;
    const version = ++this.opportunityRequestVersion;
    this.isSearchingOpportunities = true;
    this.opportunitySearchPerformed = false;
    this.opportunityError = '';
    this.opportunityResults = [];
    try {
      const results = await this.api.searchOpportunities(profileId, this.opportunityQuery.trim());
      if (version === this.opportunityRequestVersion && !this.destroyed) {
        this.opportunityResults = results;
        this.opportunitySearchPerformed = true;
      }
    } catch (error) {
      if (version === this.opportunityRequestVersion && !this.destroyed)
        this.opportunityError = this.describeError(error);
    } finally {
      if (version === this.opportunityRequestVersion && !this.destroyed) {
        this.isSearchingOpportunities = false;
        this.changeDetector.markForCheck();
      }
    }
  }

  async searchAwards(): Promise<void> {
    const prefix = this.awardPrefix.trim();
    if (prefix.length < 3 || prefix.length > 300) return;
    this.stopSummaryPolling();
    this.selectedAward = null;
    this.recompete = null;
    this.recompeteError = '';
    this.isRequestingSummary = false;
    this.isRequestingRecompete = false;
    this.awardResults = [];
    this.awardError = '';
    this.awardSearchPerformed = false;
    this.isSearchingAwards = true;
    const version = this.awardRequestVersion;
    try {
      const results = await this.api.searchAwards(this.awardSource, prefix);
      if (version !== this.awardRequestVersion || this.destroyed) return;
      this.awardResults = results;
      this.awardSearchPerformed = true;
    } catch (error) {
      if (version === this.awardRequestVersion && !this.destroyed) this.awardError = this.describeError(error);
    } finally {
      if (version === this.awardRequestVersion && !this.destroyed) {
        this.isSearchingAwards = false;
        this.changeDetector.markForCheck();
      }
    }
  }

  async selectAward(result: AwardSearchResult): Promise<void> {
    this.stopSummaryPolling();
    this.selectedAward = null;
    this.recompete = null;
    this.recompeteError = '';
    this.isRequestingSummary = false;
    this.isRequestingRecompete = false;
    this.awardError = '';
    this.isLoadingAward = true;
    const version = this.awardRequestVersion;
    try {
      await this.refreshAward(result.source, result.id, version, 0);
    } catch (error) {
      if (version === this.awardRequestVersion && !this.destroyed) this.awardError = this.describeError(error);
    } finally {
      if (version === this.awardRequestVersion && !this.destroyed) {
        this.isLoadingAward = false;
        this.changeDetector.markForCheck();
      }
    }
  }

  async requestSummary(): Promise<void> {
    const award = this.selectedAward?.award;
    if (!award) return;
    this.stopSummaryPolling();
    const version = this.awardRequestVersion;
    this.isRequestingSummary = true;
    this.awardError = '';
    try {
      await this.api.requestContractSummary(award.source, award.id);
      if (version === this.awardRequestVersion && !this.destroyed)
        await this.refreshAward(award.source, award.id, version, 0);
    } catch (error) {
      if (version === this.awardRequestVersion && !this.destroyed) this.awardError = this.describeError(error);
    } finally {
      if (version === this.awardRequestVersion && !this.destroyed) {
        this.isRequestingSummary = false;
        this.changeDetector.markForCheck();
      }
    }
  }

  async requestRecompete(): Promise<void> {
    const award = this.selectedAward?.award;
    if (!award || award.source !== 'sam') return;
    this.stopSummaryPolling();
    const version = this.awardRequestVersion;
    this.isRequestingRecompete = true;
    this.recompeteError = '';
    try {
      await this.api.requestContractRecompete(award.id);
      if (version === this.awardRequestVersion && !this.destroyed)
        await this.refreshAward(award.source, award.id, version, 0);
    } catch (error) {
      if (version === this.awardRequestVersion && !this.destroyed) this.recompeteError = this.describeError(error);
    } finally {
      if (version === this.awardRequestVersion && !this.destroyed) {
        this.isRequestingRecompete = false;
        this.changeDetector.markForCheck();
      }
    }
  }

  private async refreshAward(source: AwardSource, id: string, version: number, polls: number): Promise<void> {
    const result = await this.api.getContractAward(source, id);
    if (version !== this.awardRequestVersion || this.destroyed) return;
    this.selectedAward = result;
    if (source === 'sam') {
      try {
        const recompete = await this.api.getContractRecompete(id);
        if (version !== this.awardRequestVersion || this.destroyed) return;
        this.recompete = recompete;
        this.recompeteError = '';
      } catch (error) {
        if (version !== this.awardRequestVersion || this.destroyed) return;
        this.recompete = null;
        this.recompeteError = this.describeError(error);
      }
    }
    const pending = result.summary.status === 'queued' || result.summary.status === 'processing'
      || this.recompete?.status === 'queued' || this.recompete?.status === 'processing';
    this.summaryPollingStopped = pending && polls >= 30;
    if (pending && !this.summaryPollingStopped) {
      this.summaryPollTimer = setTimeout(() => {
        this.refreshAward(source, id, version, polls + 1).catch(error => {
          if (version === this.awardRequestVersion && !this.destroyed) {
            this.awardError = this.describeError(error);
            this.summaryPollingStopped = true;
            this.changeDetector.markForCheck();
          }
        });
      }, 10000);
    }
    this.changeDetector.markForCheck();
  }

  private stopSummaryPolling(): void {
    this.awardRequestVersion++;
    if (this.summaryPollTimer !== null) clearTimeout(this.summaryPollTimer);
    this.summaryPollTimer = null;
    this.summaryPollingStopped = false;
    this.isSearchingAwards = false;
    this.isLoadingAward = false;
    this.isRequestingSummary = false;
  }

  async signIn(): Promise<void> {
    this.errorMessage = '';
    try {
      await this.auth.signIn();
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.changeDetector.markForCheck();
    }
  }

  async signUp(): Promise<void> {
    this.errorMessage = '';
    try {
      await this.auth.signUp();
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.changeDetector.markForCheck();
    }
  }

  async signOut(): Promise<void> {
    this.errorMessage = '';
    try {
      await this.auth.signOut();
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.changeDetector.markForCheck();
    }
  }

  startAccountNameEdit(): void {
    const claims = this.account?.idTokenClaims;
    const fullName = this.account?.name?.trim().split(/\s+/) ?? [];
    const claimValue = (claim: string): string => {
      const value = claims?.[claim];
      return typeof value === 'string' ? value.trim() : '';
    };

    this.accountNameForm = {
      displayName: this.accountDisplayNameOverride || claimValue('name') || this.account?.name?.trim() || '',
      givenName: this.accountNameOverride || claimValue('given_name') || fullName[0] || '',
      surname: this.accountSurnameOverride || claimValue('family_name') || fullName.slice(1).join(' '),
    };
    this.message = '';
    this.errorMessage = '';
    this.isEditingAccountName = true;
  }

  cancelAccountNameEdit(): void {
    this.isEditingAccountName = false;
    this.accountNameForm = { displayName: '', givenName: '', surname: '' };
    this.errorMessage = '';
  }

  async saveAccountName(): Promise<void> {
    const request = {
      displayName: this.accountNameForm.displayName.trim(),
      givenName: this.accountNameForm.givenName.trim(),
      surname: this.accountNameForm.surname.trim(),
    };
    if (!request.displayName || !request.givenName || !request.surname) {
      this.errorMessage = 'Enter your display name, first name, and last name.';
      return;
    }
    if (request.displayName.length > 256 || `${request.givenName} ${request.surname}`.length > 256) {
      this.errorMessage = 'The display name and combined first and last name must each be 256 characters or fewer.';
      return;
    }

    this.isUpdatingAccountName = true;
    this.message = '';
    this.errorMessage = '';
    try {
      if (!this.account) {
        throw new Error('Sign in before editing your account name.');
      }

      await this.identityProfile.updateName(request, this.account);
      this.accountDisplayNameOverride = request.displayName;
      this.accountNameOverride = request.givenName;
      this.accountSurnameOverride = request.surname;
      this.isEditingAccountName = false;
      this.message = 'Your Entra profile name was updated. Sign in again to refresh the name in your identity token.';
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isUpdatingAccountName = false;
      this.changeDetector.markForCheck();
    }
  }

  async onProfileChanged(): Promise<void> {
    this.opportunityRequestVersion++;
    this.opportunityResults = [];
    this.opportunityError = '';
    this.opportunitySearchPerformed = false;
    this.isSearchingOpportunities = false;
    this.isEditingProfile = false;
    this.editProfileForm = this.emptyProfileForm();
    this.subscription = null;
    this.message = '';
    this.errorMessage = '';
    await Promise.all([this.loadSubscription(), this.loadAnalysis()]);
    this.changeDetector.markForCheck();
  }

  startProfileEdit(): void {
    const profile = this.selectedProfile;
    if (!profile || profile.membershipRole !== 'Owner') {
      this.errorMessage = 'Only a company profile owner can edit profile details.';
      return;
    }

    this.editProfileForm = {
      companyName: profile.companyName,
      website: profile.website ?? '',
      description: profile.description ?? '',
      capabilities: profile.capabilities ?? '',
      primaryNAICS: profile.primaryNAICS ?? '',
      samUei: profile.samUei ?? '',
    };
    this.message = '';
    this.errorMessage = '';
    this.isEditingProfile = true;
  }

  cancelProfileEdit(): void {
    this.isEditingProfile = false;
    this.editProfileForm = this.emptyProfileForm();
    this.errorMessage = '';
  }

  async saveProfileChanges(): Promise<void> {
    const profile = this.selectedProfile;
    if (!profile || profile.membershipRole !== 'Owner') {
      this.errorMessage = 'Only a company profile owner can edit profile details.';
      return;
    }

    this.isUpdatingProfile = true;
    this.message = '';
    this.errorMessage = '';
    try {
      const updated = await this.api.updateCompanyProfile(profile.id, {
        companyName: this.editProfileForm.companyName.trim(),
        website: this.optionalValue(this.editProfileForm.website),
        description: this.optionalValue(this.editProfileForm.description),
        capabilities: this.optionalValue(this.editProfileForm.capabilities),
        primaryNAICS: this.optionalValue(this.editProfileForm.primaryNAICS),
        samUei: this.optionalValue(this.editProfileForm.samUei)?.toUpperCase() ?? null,
      });
      this.isEditingProfile = false;
      this.editProfileForm = this.emptyProfileForm();
      await this.loadDashboard(updated.id);
      this.message = `Company profile "${updated.companyName}" updated.`;
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isUpdatingProfile = false;
      this.changeDetector.markForCheck();
    }
  }

  async checkAssistantStatus(): Promise<void> {
    if (!this.selectedProfileId) {
      return;
    }

    this.isCheckingAssistantStatus = true;
    this.errorMessage = '';
    try {
      await this.loadDashboard(this.selectedProfileId);
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isCheckingAssistantStatus = false;
      this.changeDetector.markForCheck();
    }
  }

  async createProfile(): Promise<void> {
    this.isSavingProfile = true;
    this.message = '';
    this.errorMessage = '';
    try {
      const created = await this.api.createCompanyProfile({
        companyName: this.profileForm.companyName.trim(),
        website: this.optionalValue(this.profileForm.website),
        description: this.optionalValue(this.profileForm.description),
        capabilities: this.optionalValue(this.profileForm.capabilities),
        primaryNAICS: this.optionalValue(this.profileForm.primaryNAICS),
        samUei: this.optionalValue(this.profileForm.samUei)?.toUpperCase() ?? null,
      });
      this.profileForm = this.emptyProfileForm();
      await this.loadDashboard(created.id);
      this.message = `Company profile "${created.companyName}" created and linked to your account.`;
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isSavingProfile = false;
      this.changeDetector.markForCheck();
    }
  }

  async toggleSubscription(): Promise<void> {
    if (!this.selectedProfile || !this.subscription || this.isUpdatingSubscription) {
      return;
    }

    const companyId = this.selectedProfile.id;
    const version = ++this.subscriptionRequestVersion;
    const subscription = this.subscription;
    this.isUpdatingSubscription = true;
    this.message = '';
    this.errorMessage = '';
    try {
      const updated = await this.api.setEmailSubscription(
        companyId,
        !subscription.enabled,
        subscription.includeGrants,
      );
      if (!this.destroyed && version === this.subscriptionRequestVersion && this.selectedProfileId === companyId) {
        this.subscription = updated;
        this.message = updated.enabled
          ? 'Analysis emails are enabled for this company profile.'
          : 'Analysis emails are turned off.';
      }
    } catch (error) {
      if (!this.destroyed && version === this.subscriptionRequestVersion && this.selectedProfileId === companyId)
        this.errorMessage = this.describeError(error);
    } finally {
      this.isUpdatingSubscription = false;
      if (!this.destroyed) this.changeDetector.markForCheck();
    }
  }

  async setGrantDigestPreference(includeGrants: boolean): Promise<void> {
    if (!this.selectedProfile || !this.subscription || this.isUpdatingSubscription) {
      return;
    }

    const companyId = this.selectedProfile.id;
    const version = ++this.subscriptionRequestVersion;
    const subscription = this.subscription;
    this.isUpdatingSubscription = true;
    this.message = '';
    this.errorMessage = '';
    try {
      const updated = await this.api.setEmailSubscription(
        companyId,
        subscription.enabled,
        includeGrants,
      );
      if (!this.destroyed && version === this.subscriptionRequestVersion && this.selectedProfileId === companyId) {
        this.subscription = updated;
        this.message = includeGrants
          ? 'Grant matches will be included in this company profile’s analysis emails.'
          : 'Grant matches will no longer be included in this company profile’s analysis emails.';
      }
    } catch (error) {
      if (!this.destroyed && version === this.subscriptionRequestVersion && this.selectedProfileId === companyId)
        this.errorMessage = this.describeError(error);
    } finally {
      this.isUpdatingSubscription = false;
      if (!this.destroyed) this.changeDetector.markForCheck();
    }
  }

  async searchAdminCompanies(): Promise<void> {
    if (!this.user?.isAdmin) {
      return;
    }

    this.errorMessage = '';
    try {
      this.adminCompanies = await this.api.getAdminCompanies(this.adminCompanySearch.trim());
      if (!this.adminCompanies.some(company => company.id === this.selectedAdminCompanyId)) {
        this.selectedAdminCompanyId = this.adminCompanies[0]?.id ?? '';
      }
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.changeDetector.markForCheck();
    }
  }

  async askAssistant(): Promise<void> {
    if (!this.question.trim()) {
      return;
    }

    if (this.user?.isAdmin && !this.selectedAdminCompanyId) {
      this.errorMessage = 'Select an AI company profile before asking an administrator question.';
      return;
    }

    this.isAsking = true;
    this.answer = '';
    this.errorMessage = '';
    try {
      const selectedProfile = this.selectedProfile;
      const companyProfileId = this.user?.isAdmin || !selectedProfile
        ? undefined
        : selectedProfile.id;
      const adminCompanyId = this.user?.isAdmin ? this.selectedAdminCompanyId : undefined;
      const result = await this.api.ask(this.question.trim(), companyProfileId, adminCompanyId);
      this.answer = result.answer;
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isAsking = false;
      this.changeDetector.markForCheck();
    }
  }

  private async loadDashboard(preferredProfileId?: string): Promise<void> {
    this.user = await this.api.getCurrentUser();
    if (this.user.isAdmin) {
      this.adminCompanies = await this.api.getAdminCompanies();
      if (!this.adminCompanies.some(company => company.id === this.selectedAdminCompanyId)) {
        this.selectedAdminCompanyId = this.adminCompanies[0]?.id ?? '';
      }
    } else {
      this.adminCompanies = [];
      this.selectedAdminCompanyId = '';
    }

    const preferred = this.profiles.find(profile => profile.id === preferredProfileId);
    const current = this.profiles.find(profile => profile.id === this.selectedProfileId);
    this.selectedProfileId = (preferred ?? current ?? this.profiles[0])?.id ?? '';
    await Promise.all([this.loadSubscription(), this.loadAnalysis()]);
  }

  private stopAnalysisPolling(): void {
    this.analysisRequestVersion++;
    if (this.analysisPollTimer !== null) clearTimeout(this.analysisPollTimer);
    this.analysisPollTimer = null;
  }

  private async loadAnalysis(): Promise<void> {
    this.stopAnalysisPolling();
    this.analysis = null;
    this.analysisError = '';
    const companyId = this.selectedProfileId;
    if (!companyId) return;
    await this.refreshAnalysis(companyId, this.analysisRequestVersion);
  }

  async requestAnalysis(): Promise<void> {
    const companyId = this.selectedProfileId;
    if (!companyId || this.isRequestingAnalysis) return;
    this.isRequestingAnalysis = true;
    this.analysisError = '';
    try {
      await this.api.requestCompanyAnalysis(companyId);
      if (!this.destroyed && this.selectedProfileId === companyId)
        await this.loadAnalysis();
    } catch (error) {
      if (!this.destroyed && this.selectedProfileId === companyId)
        this.analysisError = this.describeError(error);
    } finally {
      this.isRequestingAnalysis = false;
      if (!this.destroyed) this.changeDetector.markForCheck();
    }
  }

  private async refreshAnalysis(companyId: string, version: number): Promise<void> {
    try {
      const analysis = await this.api.getCompanyAnalysis(companyId);
      if (this.destroyed || version !== this.analysisRequestVersion) return;
      this.analysis = analysis;
      this.analysisError = '';
      if (analysis.status === 'queued' || analysis.status === 'processing') {
        this.analysisPollTimer = setTimeout(() => {
          void this.refreshAnalysis(companyId, version);
        }, 15000);
      }
    } catch (error) {
      if (this.destroyed || version !== this.analysisRequestVersion) return;
      this.analysisError = this.describeError(error);
    } finally {
      if (!this.destroyed && version === this.analysisRequestVersion)
        this.changeDetector.markForCheck();
    }
  }

  private async loadSubscription(): Promise<void> {
    const version = ++this.subscriptionRequestVersion;
    const companyId = this.selectedProfileId;
    this.subscription = null;
    if (!companyId) return;

    try {
      const subscription = await this.api.getEmailSubscription(companyId);
      if (!this.destroyed && version === this.subscriptionRequestVersion && this.selectedProfileId === companyId)
        this.subscription = subscription;
    } catch (error) {
      if (!this.destroyed && version === this.subscriptionRequestVersion && this.selectedProfileId === companyId)
        this.errorMessage = this.describeError(error);
    }
  }

  private emptyProfileForm(): CreateCompanyProfileRequest {
    return {
      companyName: '',
      website: '',
      description: '',
      capabilities: '',
      primaryNAICS: '',
      samUei: '',
    };
  }

  private optionalValue(value: string | null): string | null {
    const trimmed = value?.trim();
    return trimmed ? trimmed : null;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      const detail = error.error?.detail ?? error.error?.title ?? error.error?.error?.message;
      if (typeof detail === 'string') {
        return detail;
      }

      if (error.status === 0) {
        return 'The API could not be reached. Check the API URL and allowed browser origin.';
      }

      return `The API request failed with status ${error.status}.`;
    }

    return error instanceof Error ? error.message : 'An unexpected error occurred.';
  }
}
