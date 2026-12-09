import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountInfo } from '@azure/msal-browser';
import { AssistantApiService } from './assistant-api.service';
import { AuthService } from './auth.service';
import {
  CompanyProfile,
  CreateCompanyProfileRequest,
  EmailSubscription,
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
  selectedProfileId = '';
  subscription: EmailSubscription | null = null;
  profileForm: CreateCompanyProfileRequest = this.emptyProfileForm();
  question = '';
  answer = '';
  message = '';
  errorMessage = '';
  isLoading = true;
  isSavingProfile = false;
  isUpdatingSubscription = false;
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
    this.subscription = null;
    this.message = '';
    this.errorMessage = '';
    await this.loadSubscription();
    this.changeDetector.markForCheck();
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

  async askAssistant(): Promise<void> {
    if (!this.selectedProfile || !this.question.trim()) {
      return;
    }

    this.isAsking = true;
    this.answer = '';
    this.errorMessage = '';
    try {
      const result = await this.api.ask(this.selectedProfile.id, this.question.trim());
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
