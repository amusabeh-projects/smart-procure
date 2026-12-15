export interface BranchDTO {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  address?: string | null;
  phone?: string | null;
  isActive: boolean;
  createdAt?: string;
}
