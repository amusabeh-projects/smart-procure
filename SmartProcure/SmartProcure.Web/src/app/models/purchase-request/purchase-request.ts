export interface PurchaseRequestLineDTO {
  id: number;
  productId: number | null;
  quantity: number;
  estimatedUnitPrice: number;
  notes?: string | null;
  productName?: string;
  productSku?: string;
}

export interface PurchaseRequestAttachmentDTO {
  id: number;
  name: string;
  path: string;
}

export interface PurchaseRequestDTO {
  id: number;
  number?: string;
  requesterId: number;
  branchId: number | null;
  departmentId?: number | null;
  priorityId: number | null;
  statusId: number;
  requiredDate?: string | null;
  justification?: string | null;
  statusReason?: string | null;
  submittedAt?: string | null;
  approvedAt?: string | null;
  createdAt: string;
  requesterName?: string;
  approvedByName?: string;
  branchName?: string;
  departmentName?: string;
  priorityName?: string;
  statusName?: string;
  estimatedTotal: number;
  lines: PurchaseRequestLineDTO[];
  savedAttachments?: PurchaseRequestAttachmentDTO[];
}
