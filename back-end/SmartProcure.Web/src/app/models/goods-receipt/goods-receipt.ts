export interface GoodsReceiptLineDTO {
  id: number;
  purchaseOrderLineId: number;
  productId: number;
  quantity: number;
  productName?: string;
  productSku?: string;
}

export interface GoodsReceiptDTO {
  id: number;
  number?: string;
  purchaseOrderId: number;
  warehouseId: number;
  receivedAt: string;
  notes?: string | null;
  createdAt: string;
  purchaseOrderNumber?: string;
  supplierName?: string;
  warehouseName?: string;
  receivedByName?: string;
  lines: GoodsReceiptLineDTO[];
}
