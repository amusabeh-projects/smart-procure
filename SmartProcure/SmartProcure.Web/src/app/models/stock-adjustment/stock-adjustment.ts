export interface StockAdjustmentLineDTO {
  id: number;
  productId: number | null;
  quantityChange: number;
  productName?: string;
  productSku?: string;
}

export interface StockAdjustmentDTO {
  id: number;
  number?: string;
  warehouseId: number | null;
  reasonId: number | null;
  adjustedAt: string;
  notes?: string | null;
  createdAt: string;
  warehouseName?: string;
  reasonName?: string;
  adjustedByName?: string;
  lines: StockAdjustmentLineDTO[];
}
