// Shapes of the SmartProcure API (Phase 3). Enums arrive as names.

export type TenantState = 'Trial' | 'Active' | 'Grace' | 'ReadOnly' | 'Suspended';
export type MemberStatus = 'Invited' | 'Active' | 'Disabled';
export type ScopeType = 'Organization' | 'Branch' | 'Department' | 'Warehouse' | 'Own';

export interface TokenResponse {
  accessToken: string;
  expiresAt: string;
  tenantId: string | null;
}

export interface NextStep {
  status: 'mfa_required' | 'mfa_setup_required';
  challenge: string;
}

export interface MfaSetup {
  secret: string;
  setupUri: string;
}

export interface MfaEnabled {
  recoveryCodes: string[];
  session: TokenResponse | null;
}

export interface SlugCheck {
  available: boolean;
  reason: string | null;
}

export interface MeAccount {
  id: string;
  email: string;
  preferredLanguage: string;
  mfaEnabled: boolean;
  hasPassword: boolean;
}

export interface MeOrganization {
  tenantId: string;
  name: string;
  slug: string;
  state: TenantState;
  membershipId: string | null;
  displayName: string | null;
}

export interface MeMembership {
  tenantId: string;
  name: string;
  slug: string;
  state: TenantState;
  membershipId: string;
  displayName: string;
  isCurrent: boolean;
}

export interface Me {
  account: MeAccount;
  organization: MeOrganization | null;
  memberships: MeMembership[];
}

export interface DataScope {
  all: boolean;
  branches: string[];
  departments: string[];
  warehouses: string[];
  own: boolean;
}

export interface MyPermissions {
  pv: number;
  permissions: string[];
  scopes: Record<string, DataScope>;
  modules: string[];
}

export interface SessionInfo {
  sessionId: string;
  tenantId: string | null;
  startedAt: string;
  lastUsedAt: string | null;
  ipAddress: string | null;
  userAgent: string | null;
  isCurrent: boolean;
}

export interface Branch {
  id: string;
  code: string;
  name: string;
  isActive: boolean;
}

export interface MemberRole {
  roleId: string;
  code: string;
  name: string;
  scopeType: ScopeType;
  scopeId: string | null;
}

export interface Member {
  id: string;
  displayName: string;
  email: string;
  status: MemberStatus;
  isOwner: boolean;
  mfaEnabled: boolean;
  defaultBranchId: string | null;
  managerId: string | null;
  roles: MemberRole[];
}

export interface Role {
  id: string;
  code: string;
  name: string;
  isOwner: boolean;
  permissions: string[];
}

export interface RoleGrant {
  roleId: string;
  scopeType: ScopeType;
  scopeId: string | null;
}

export interface InvitationInfo {
  organizationName: string;
  email: string;
  hasAccount: boolean;
}

export interface OnboardingProfile {
  nameEn: string;
  nameAr: string | null;
  legalName: string | null;
  taxNumber: string | null;
}

export interface RegionState {
  baseCurrency: string;
  currencyLocked: boolean;
  language: string;
  timeZone: string;
  fiscalYearStartMonth: number;
}

export interface StoreState {
  id: string;
  code: string;
  nameEn: string;
  nameAr: string | null;
}

export interface BranchState extends StoreState {
  warehouses: StoreState[];
}

export interface ModuleState {
  code: string;
  core: boolean;
  inPlan: boolean;
  enabled: boolean;
}

export interface LimitUse {
  used: number;
  max: number | null;
}

export interface OnboardingState {
  completedSteps: number[];
  profile: OnboardingProfile;
  region: RegionState;
  branches: BranchState[];
  modules: ModuleState[];
  limits: Record<string, LimitUse>;
}
