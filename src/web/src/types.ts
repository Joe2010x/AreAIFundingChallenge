export type Eligibility = 'Pass' | 'Fail' | 'Unknown'
export type OpportunityStatus = 'Open' | 'ClosingSoon' | 'Closed' | 'NeedsVerification'
export type FundingType = 'Grant' | 'Loan' | 'TaxRelief'

export interface Overview {
  municipalityCode: string
  municipalityName: string
  businessCount: number
  workplaceCount: number
  confirmedSupport2025Sek: number
  confirmedSupport2025AwardDecisions: number
  publishedIndividualDecisions: number
  unverifiedCases: number
  opportunitiesOpen: number
  supportBreakdown: { supportType: string; count: number; totalSek: number }[]
  asOf: string
  sourceNote: string
  disclaimer: string
}

export interface Business {
  orgNumber: string
  companyName: string
  legalForm: string
  municipalityCode: string
  workplaceId: string
  sniCode: string
  industry: string
  address: string
  employees: number | null
}

export interface BusinessesResponse {
  dataSource: string
  warning: string | null
  count: number
  businesses: Business[]
}

export interface Opportunity {
  id: string
  name: string
  provider: string
  fundingType: FundingType
  description: string
  targetIndustries: string[]
  eligibleLocations: string[]
  deadline: string | null
  status: OpportunityStatus
  amountMinSek: number | null
  amountMaxSek: number | null
  officialUrl: string
  lastVerified: string | null
}

export interface RuleEvaluation {
  requirement: string
  result: Eligibility
  detail: string
}

export interface Match {
  score: number
  status: OpportunityStatus
  eligibility: Eligibility
  rules: RuleEvaluation[]
}

export interface RoadmapItemView {
  opportunity: Opportunity
  match: Match
}

export interface Roadmap {
  profile: {
    id: string
    orgNumber: string | null
    companyName: string
    location: string
    industry: string
    employees: number | null
  }
  pastGrants: {
    id: string
    companyNameRaw: string
    year: number
    amountSek: number | null
    supportType: string
    confidence: string
    sourceUrl: string
    lastVerified: string | null
    note: string
  }[]
  availableNow: RoadmapItemView[]
  deadlines: { opportunityId: string; name: string; provider: string; deadline: string; officialUrl: string }[]
  possiblyMissed: { opportunityId: string; name: string; provider: string; reason: string; officialUrl: string }[]
  disclaimer: string
}

export interface RoadmapSummary {
  orgNumber: string
  companyName: string
  industry: string
  employees: number | null
  availableNow: number
  closingSoon: number
  topMatch: { name: string; score: number; eligibility: Eligibility } | null
}

export interface RoadmapsResponse {
  dataSource: string
  warning: string | null
  count: number
  roadmaps: RoadmapSummary[]
  disclaimer: string
}

export type SourceState = 'Live' | 'Fallback' | 'Degraded' | 'Unavailable'

export interface SourceStatus {
  key: string
  name: string
  state: SourceState
  requiredEnvVar: string | null
  message: string
  credentialUrl: string | null
  fallback: string | null
  isLive: boolean
}

export interface SourceStatusResponse {
  sources: SourceStatus[]
}

/** Live Åre (2321) context — every figure is nullable; null = not available, never guessed. */
export interface AreContext {
  municipalityCode: string
  municipalityName: string
  employment: {
    municipalityCode: string
    municipalityName: string
    metric: string
    period: string
    value: number
    source: string
  } | null
  unemployment: {
    kpiId: string
    title: string
    period: number
    value: number | null
    municipality: string
    municipalityName: string
    source: string
  } | null
}
