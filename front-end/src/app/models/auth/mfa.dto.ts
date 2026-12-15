export interface MfaSetupDto {
  secret: string;
  otpAuthUri: string;
}

export interface MfaVerifyDto {
  mfaToken: string;
  code: string;
}
