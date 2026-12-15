export interface ProductDTO {
  id: number;
  sku: string;
  name: string;
  nameAr?: string | null;
  description?: string | null;
  barcode?: string | null;
  categoryId: number | null;
  categoryName?: string;
  unitOfMeasureId: number | null;
  unitOfMeasureName?: string;
  minimumStock: number;
  reorderQuantity: number;
  lastPurchasePrice: number;
  isActive: boolean;
  createdAt?: string;
}
