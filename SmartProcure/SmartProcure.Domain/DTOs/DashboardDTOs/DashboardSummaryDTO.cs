namespace SmartProcure.Domain.DTOs.DashboardDTOs
{
    public class DashboardSummaryDTO
    {
        public int MyOpenRequests { get; set; }
        public int RequestsAwaitingApproval { get; set; }
        public int ApprovedRequestsToOrder { get; set; }
        public int OpenPurchaseOrders { get; set; }
        public int LowStockItems { get; set; }
        public int ActiveSuppliers { get; set; }
        public int ActiveProducts { get; set; }
        public decimal OpenOrdersValue { get; set; }
        public string? CurrencyCode { get; set; }
    }
}
