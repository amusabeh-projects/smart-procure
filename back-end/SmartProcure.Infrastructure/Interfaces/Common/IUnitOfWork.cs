using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Entities.Lookup;
using SmartProcure.Infrastructure.Persistence.DBContext;
using Microsoft.EntityFrameworkCore.Storage;

namespace SmartProcure.Infrastructure.Interfaces.Common
{
    public interface IUnitOfWork
    {
        ApplicationDbContext Context { get; }
        IBaseRepository<Tenant> TenantRepository { get; }
        IBaseRepository<User> UserRepository { get; }
        IBaseRepository<Role> RoleRepository { get; }
        IBaseRepository<Branch> BranchRepository { get; }
        IBaseRepository<Warehouse> WarehouseRepository { get; }
        IBaseRepository<Department> DepartmentRepository { get; }
        IBaseRepository<ProductCategory> ProductCategoryRepository { get; }
        IBaseRepository<UnitOfMeasure> UnitOfMeasureRepository { get; }
        IBaseRepository<Product> ProductRepository { get; }
        IBaseRepository<Supplier> SupplierRepository { get; }
        IBaseRepository<PurchaseRequest> PurchaseRequestRepository { get; }
        IBaseRepository<PurchaseRequestLine> PurchaseRequestLineRepository { get; }
        IBaseRepository<PurchaseRequestAttachment> PurchaseRequestAttachmentRepository { get; }
        IBaseRepository<PurchaseOrder> PurchaseOrderRepository { get; }
        IBaseRepository<PurchaseOrderLine> PurchaseOrderLineRepository { get; }
        IBaseRepository<GoodsReceipt> GoodsReceiptRepository { get; }
        IBaseRepository<GoodsReceiptLine> GoodsReceiptLineRepository { get; }
        IBaseRepository<StockBalance> StockBalanceRepository { get; }
        IBaseRepository<StockTransaction> StockTransactionRepository { get; }
        IBaseRepository<StockAdjustment> StockAdjustmentRepository { get; }
        IBaseRepository<StockAdjustmentLine> StockAdjustmentLineRepository { get; }
        IBaseRepository<UserStatus> UserStatusRepository { get; }
        IBaseRepository<TenantStatus> TenantStatusRepository { get; }
        IBaseRepository<Industry> IndustryRepository { get; }
        IBaseRepository<Currency> CurrencyRepository { get; }
        IBaseRepository<Country> CountryRepository { get; }
        IBaseRepository<SubscriptionPlan> SubscriptionPlanRepository { get; }
        IBaseRepository<RequestStatus> RequestStatusRepository { get; }
        IBaseRepository<RequestPriority> RequestPriorityRepository { get; }
        IBaseRepository<PurchaseOrderStatus> PurchaseOrderStatusRepository { get; }
        IBaseRepository<PaymentTerm> PaymentTermRepository { get; }
        IBaseRepository<SupplierStatus> SupplierStatusRepository { get; }
        IBaseRepository<TransactionType> TransactionTypeRepository { get; }
        IBaseRepository<AdjustmentReason> AdjustmentReasonRepository { get; }
        IDbContextTransaction BeginTransaction();
        Task BaseCommit();
        Task SaveChangesAsync();
    }
}
