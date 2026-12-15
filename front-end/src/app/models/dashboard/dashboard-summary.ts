export interface DashboardSummaryDTO {
  myOpenRequests: number;
  requestsAwaitingApproval: number;
  approvedRequestsToOrder: number;
  openPurchaseOrders: number;
  lowStockItems: number;
  activeSuppliers: number;
  activeProducts: number;
  openOrdersValue: number;
  currencyCode?: string;
}
