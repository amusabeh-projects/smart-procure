export interface ProductCategoryDTO {
  id: number;
  code: string;
  name: string;
  nameAr?: string | null;
  parentId?: number | null;
  parentName?: string;
  isActive: boolean;
  createdAt?: string;
}
