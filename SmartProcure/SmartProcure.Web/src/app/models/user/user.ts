export interface UserDTO {
  id: number;
  email: string;
  fullName: string;
  password?: string | null;
  phone?: string | null;
  roleId: number;
  statusId: number;
  branchId?: number | null;
  departmentId?: number | null;
  preferredLanguage: string;
  mfaEnabled: boolean;
  lastLoginAt?: string | null;
  createdAt: string;
  roleName?: string;
  statusName?: string;
  branchName?: string;
  departmentName?: string;
}

export interface ProfileDTO {
  id: number;
  email: string;
  fullName: string;
  phone?: string | null;
  preferredLanguage: string;
  roleId: number;
  roleName?: string;
  mfaEnabled: boolean;
  organizationName?: string;
}

export interface ChangePasswordDTO {
  currentPassword: string;
  newPassword: string;
}
