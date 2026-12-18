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

export interface CompanyAnalysis {
  status: 'not_requested' | 'queued' | 'processing' | 'completed' | 'failed';
  requestVersion: number | null;
  requestedUtc: string | null;
  completedUtc: string | null;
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

export interface OpportunitySearchResult {
  opportunityId: string;
  noticeId: string | null;
  opportunityKind: string | null;
  title: string | null;
  agency: string | null;
  naicsCode: string | null;
  uiLink: string | null;
  descriptionExcerpt: string | null;
  fitScore: number | null;
  recommendation: string | null;
  scoreStatus: 'not_scored' | 'queued' | 'processing' | 'failed' | 'ready' | 'stale';
}

export type AwardSource = 'sam' | 'usaspending';

export interface RecompeteState {
  status: 'not_requested' | 'queued' | 'processing' | 'ready' | 'failed' | 'stale';
  estimatedRecompeteDate: string | null;
  confidenceScore: number | null;
  recommendedPreparationDate: string | null;
  generatedUtc: string | null;
}

export interface AwardSearchResult {
  source: AwardSource;
  id: string;
  awardNumber: string;
  recordKey: string | null;
  agency: string | null;
  vendor: string | null;
}

export interface ContractAward {
  award: AwardSearchResult & {
    generatedId: string | null;
    description: string | null;
    amount: string | null;
    potentialAmount: string | null;
    signedDate: string | null;
    startDate: string | null;
    endDate: string | null;
    naics: string | null;
    psc: string | null;
    competition: string | null;
    setAside: string | null;
    productOrService: string | null;
  };
  summary: {
    status: 'not_requested' | 'queued' | 'processing' | 'ready' | 'failed' | 'stale';
    summary: string | null;
    generatedUtc: string | null;
    modelVersion: string | null;
  };
}
