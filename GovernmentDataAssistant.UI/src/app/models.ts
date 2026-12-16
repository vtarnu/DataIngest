export interface CompanyProfile {
  id: string;
  companyName: string;
  website: string | null;
  description: string | null;
  capabilities: string | null;
  primaryNAICS: string | null;
  samEntityId: string | null;
  samUei: string | null;
  samLegalBusinessName: string | null;
  samRegistrationStatus: string | null;
  isSAMRegistered: boolean;
  samVerificationCurrent: boolean;
  samLastVerifiedUtc: string | null;
  aiCompanyProfileId: string | null;
  createdAt: string;
  updatedAt: string;
  createdByUserId: string;
  membershipRole: string;
}

export interface UserSummary {
  id: string;
  email: string | null;
  emailVerified: boolean;
  createdAt: string;
  companyProfiles: CompanyProfile[];
  isAdmin: boolean;
}

export interface UpdateIdentityProfileRequest {
  displayName: string;
  givenName: string;
  surname: string;
}

export interface AdminCompanySummary {
  id: string;
  uei: string | null;
  companyName: string | null;
}

export interface CreateCompanyProfileRequest {
  companyName: string;
  website: string | null;
  description: string | null;
  capabilities: string | null;
  primaryNAICS: string | null;
  samUei: string | null;
}

export interface UpdateCompanyProfileRequest {
  companyName: string;
  website: string | null;
  description: string | null;
  capabilities: string | null;
  primaryNAICS: string | null;
  samUei: string | null;
}

export interface EmailSubscription {
  enabled: boolean;
  includeGrants: boolean;
  email: string | null;
  emailVerified: boolean;
  deliveryConfigured: boolean;
}

export interface AssistantAnswer {
  answer: string;
}
