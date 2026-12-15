export class PagedQuery {
  pageNumber!: number;
  pageSize!: number;
  searchText?: string | null;
  sortBy?: string | null;
  isSortDescending?: boolean;
  userId?: number;
  statusId?: number | null;
  roleId?: number | null;
  branchId?: number | null;
  warehouseId?: number | null;
  departmentId?: number | null;
  categoryId?: number | null;
  supplierId?: number | null;
  productId?: number | null;
  purchaseOrderId?: number | null;
  isActive?: boolean | null;
  isLowStock?: boolean | null;
  isMine?: boolean | null;
  fromDate?: string | null;
  toDate?: string | null;
}
