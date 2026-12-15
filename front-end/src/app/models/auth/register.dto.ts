export interface RegisterDto {
  fullName: string;
  email: string;
  password: string;
  organizationName: string;
  slug: string;
  countryId: number | null;
  industryId: number | null;
  preferredLanguage: string;
}
