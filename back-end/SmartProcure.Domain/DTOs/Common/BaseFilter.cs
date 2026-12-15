namespace SmartProcure.Domain.Common
{
    public class BaseFilter
    {
        public string? SearchText { get; set; }
        public string? SortBy { get; set; }
        public bool IsSortDescending { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int? StatusId { get; set; }
        public int? RoleId { get; set; }
        public int? UserId { get; set; }
        public int? BranchId { get; set; }
        public int? WarehouseId { get; set; }
        public int? DepartmentId { get; set; }
        public int? CategoryId { get; set; }
        public int? SupplierId { get; set; }
        public int? ProductId { get; set; }
        public int? PurchaseOrderId { get; set; }
        public bool? IsActive { get; set; }
        public bool? IsLowStock { get; set; }
        public bool? IsMine { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}
