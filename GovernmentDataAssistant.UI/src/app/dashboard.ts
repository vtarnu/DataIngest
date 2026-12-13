import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountInfo } from '@azure/msal-browser';
import { AssistantApiService } from './assistant-api.service';
import { AuthService } from './auth.service';
import {
  AdminCompanySummary,
  CompanyProfile,
  CreateCompanyProfileRequest,
  EmailSubscription,
  UpdateCompanyProfileRequest,
  UserSummary,
} from './models';

@Component({
  imports: [CommonModule, FormsModule],
  selector: 'app-dashboard',
  styleUrl: './dashboard.scss',
  templateUrl: './dashboard.html',
})
export class Dashboard implements OnInit {
  account: AccountInfo | null = null;
  user: UserSummary | null = null;
  adminCompanies: AdminCompanySummary[] = [];
  adminCompanySearch = '';
  selectedAdminCompanyId = '';
  selectedProfileId = '';
  subscription: EmailSubscription | null = null;
  profileForm: CreateCompanyProfileRequest = this.emptyProfileForm();
  editProfileForm: UpdateCompanyProfileRequest = this.emptyProfileForm();
  question = '';
  answer = '';
  message = '';
  errorMessage = '';
  isLoading = true;
  isSavingProfile = false;
  isEditingProfile = false;
  isUpdatingProfile = false;
  isUpdatingSubscription = false;
  isCheckingAssistantStatus = false;
  isAsking = false;

  constructor(
    readonly auth: AuthService,
    private readonly api: AssistantApiService,
    private readonly changeDetector: ChangeDetectorRef,
  ) {}

  get identityConfigured(): boolean {
    return this.auth.isConfigured;
  }

  get profiles(): CompanyProfile[] {
    return this.user?.companyProfiles ?? [];
  }

  get selectedProfile(): CompanyProfile | undefined {
    return this.profiles.find(profile => profile.id === this.selectedProfileId);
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

  async onProfileChanged(): Promise<void> {
    this.isEditingProfile = false;
    this.editProfileForm = this.emptyProfileForm();
    this.subscription = null;
    this.message = '';
    this.errorMessage = '';
    await this.loadSubscription();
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
    if (!this.selectedProfile || !this.subscription) {
      return;
    }

    this.isUpdatingSubscription = true;
    this.message = '';
    this.errorMessage = '';
    try {
      this.subscription = await this.api.setEmailSubscription(
        this.selectedProfile.id,
        !this.subscription.enabled,
      );
      this.message = this.subscription.enabled
        ? 'Daily AI opportunity emails are enabled for this company profile.'
        : 'Daily AI opportunity emails are turned off.';
    } catch (error) {
      this.errorMessage = this.describeError(error);
    } finally {
      this.isUpdatingSubscription = false;
      this.changeDetector.markForCheck();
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
      const companyProfileId = this.user?.isAdmin ? undefined
        : this.selectedProfile?.aiCompanyProfileId ? this.selectedProfile.id : undefined;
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
    await this.loadSubscription();
  }

  private async loadSubscription(): Promise<void> {
    if (!this.selectedProfileId) {
      this.subscription = null;
      return;
    }

    try {
      this.subscription = await this.api.getEmailSubscription(this.selectedProfileId);
    } catch (error) {
      this.subscription = null;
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
      const detail = error.error?.detail ?? error.error?.title;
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
