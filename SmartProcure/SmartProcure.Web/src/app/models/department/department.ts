export interface DepartmentDTO {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  branchId?: number | null;
  branchName?: string;
  isActive: boolean;
  createdAt?: string;
}
