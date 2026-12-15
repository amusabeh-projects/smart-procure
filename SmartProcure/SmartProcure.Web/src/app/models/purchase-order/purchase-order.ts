export interface PurchaseOrderLineDTO {
  id: number;
  productId: number | null;
  quantity: number;
  unitPrice: number;
  receivedQuantity: number;
  lineTotal: number;
  productName?: string;
  productSku?: string;
}

export interface PurchaseOrderDTO {
  id: number;
  number?: string;
  supplierId: number | null;
  purchaseRequestId?: number | null;
  branchId: number;
  warehouseId: number | null;
  statusId: number;
  currencyId: number | null;
  orderDate: string;
  expectedDate?: string | null;
  notes?: string | null;
  totalAmount: number;
  issuedAt?: string | null;
  createdAt: string;
  supplierName?: string;
  purchaseRequestNumber?: string;
  branchName?: string;
  warehouseName?: string;
  statusName?: string;
  currencyCode?: string;
  createdByName?: string;
  lines: PurchaseOrderLineDTO[];
}
