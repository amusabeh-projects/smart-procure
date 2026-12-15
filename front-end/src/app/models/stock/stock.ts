export interface StockBalanceDTO {
  id: number;
  warehouseId: number;
  productId: number;
  quantity: number;
  warehouseName?: string;
  productName?: string;
  productSku?: string;
  unitOfMeasureName?: string;
  minimumStock: number;
  isLowStock: boolean;
}

export interface StockTransactionDTO {
  id: number;
  warehouseId: number;
  productId: number;
  transactionTypeId: number;
  quantity: number;
  balanceAfter: number;
  referenceNumber: string;
  notes?: string | null;
  createdAt: string;
  warehouseName?: string;
  productName?: string;
  productSku?: string;
  transactionTypeName?: string;
  userName?: string;
}
