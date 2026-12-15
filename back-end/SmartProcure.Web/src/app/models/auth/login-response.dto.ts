export interface LoginResponseDto {
  token: string | null;
  expireDurationInMinutes: number;
  roleId: number;
  tenantId: number;
  isSetupCompleted: boolean;
  preferredLanguage: string;
  /** Owners sign in in two steps: complete them with mfaToken. */
  requiresMfa: boolean;
  requiresMfaSetup: boolean;
  mfaToken: string | null;
}
