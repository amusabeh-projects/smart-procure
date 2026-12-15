using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Entities.Lookup;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Persistence.DBContext;
using Microsoft.EntityFrameworkCore.Storage;

namespace SmartProcure.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    private IBaseRepository<Tenant> _tenantRepository;
    private IBaseRepository<User> _userRepository;
    private IBaseRepository<Role> _roleRepository;
    private IBaseRepository<Branch> _branchRepository;
    private IBaseRepository<Warehouse> _warehouseRepository;
    private IBaseRepository<Department> _departmentRepository;
    private IBaseRepository<ProductCategory> _productCategoryRepository;
    private IBaseRepository<UnitOfMeasure> _unitOfMeasureRepository;
    private IBaseRepository<Product> _productRepository;
    private IBaseRepository<Supplier> _supplierRepository;
    private IBaseRepository<PurchaseRequest> _purchaseRequestRepository;
    private IBaseRepository<PurchaseRequestLine> _purchaseRequestLineRepository;
    private IBaseRepository<PurchaseRequestAttachment> _purchaseRequestAttachmentRepository;
    private IBaseRepository<PurchaseOrder> _purchaseOrderRepository;
    private IBaseRepository<PurchaseOrderLine> _purchaseOrderLineRepository;
    private IBaseRepository<GoodsReceipt> _goodsReceiptRepository;
    private IBaseRepository<GoodsReceiptLine> _goodsReceiptLineRepository;
    private IBaseRepository<StockBalance> _stockBalanceRepository;
    private IBaseRepository<StockTransaction> _stockTransactionRepository;
    private IBaseRepository<StockAdjustment> _stockAdjustmentRepository;
    private IBaseRepository<StockAdjustmentLine> _stockAdjustmentLineRepository;
    private IBaseRepository<UserStatus> _userStatusRepository;
    private IBaseRepository<TenantStatus> _tenantStatusRepository;
    private IBaseRepository<Industry> _industryRepository;
    private IBaseRepository<Currency> _currencyRepository;
    private IBaseRepository<Country> _countryRepository;
    private IBaseRepository<SubscriptionPlan> _subscriptionPlanRepository;
    private IBaseRepository<RequestStatus> _requestStatusRepository;
    private IBaseRepository<RequestPriority> _requestPriorityRepository;
    private IBaseRepository<PurchaseOrderStatus> _purchaseOrderStatusRepository;
    private IBaseRepository<PaymentTerm> _paymentTermRepository;
    private IBaseRepository<SupplierStatus> _supplierStatusRepository;
    private IBaseRepository<TransactionType> _transactionTypeRepository;
    private IBaseRepository<AdjustmentReason> _adjustmentReasonRepository;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public IBaseRepository<Tenant> TenantRepository =>
       _tenantRepository ??= new BaseRepository<Tenant>(_context);
    public IBaseRepository<User> UserRepository =>
       _userRepository ??= new BaseRepository<User>(_context);
    public IBaseRepository<Role> RoleRepository =>
       _roleRepository ??= new BaseRepository<Role>(_context);
    public IBaseRepository<Branch> BranchRepository =>
       _branchRepository ??= new BaseRepository<Branch>(_context);
    public IBaseRepository<Warehouse> WarehouseRepository =>
       _warehouseRepository ??= new BaseRepository<Warehouse>(_context);
    public IBaseRepository<Department> DepartmentRepository =>
       _departmentRepository ??= new BaseRepository<Department>(_context);
    public IBaseRepository<ProductCategory> ProductCategoryRepository =>
       _productCategoryRepository ??= new BaseRepository<ProductCategory>(_context);
    public IBaseRepository<UnitOfMeasure> UnitOfMeasureRepository =>
       _unitOfMeasureRepository ??= new BaseRepository<UnitOfMeasure>(_context);
    public IBaseRepository<Product> ProductRepository =>
       _productRepository ??= new BaseRepository<Product>(_context);
    public IBaseRepository<Supplier> SupplierRepository =>
       _supplierRepository ??= new BaseRepository<Supplier>(_context);
    public IBaseRepository<PurchaseRequest> PurchaseRequestRepository =>
       _purchaseRequestRepository ??= new BaseRepository<PurchaseRequest>(_context);
    public IBaseRepository<PurchaseRequestLine> PurchaseRequestLineRepository =>
       _purchaseRequestLineRepository ??= new BaseRepository<PurchaseRequestLine>(_context);
    public IBaseRepository<PurchaseRequestAttachment> PurchaseRequestAttachmentRepository =>
       _purchaseRequestAttachmentRepository ??= new BaseRepository<PurchaseRequestAttachment>(_context);
    public IBaseRepository<PurchaseOrder> PurchaseOrderRepository =>
       _purchaseOrderRepository ??= new BaseRepository<PurchaseOrder>(_context);
    public IBaseRepository<PurchaseOrderLine> PurchaseOrderLineRepository =>
       _purchaseOrderLineRepository ??= new BaseRepository<PurchaseOrderLine>(_context);
    public IBaseRepository<GoodsReceipt> GoodsReceiptRepository =>
       _goodsReceiptRepository ??= new BaseRepository<GoodsReceipt>(_context);
    public IBaseRepository<GoodsReceiptLine> GoodsReceiptLineRepository =>
       _goodsReceiptLineRepository ??= new BaseRepository<GoodsReceiptLine>(_context);
    public IBaseRepository<StockBalance> StockBalanceRepository =>
       _stockBalanceRepository ??= new BaseRepository<StockBalance>(_context);
    public IBaseRepository<StockTransaction> StockTransactionRepository =>
       _stockTransactionRepository ??= new BaseRepository<StockTransaction>(_context);
    public IBaseRepository<StockAdjustment> StockAdjustmentRepository =>
       _stockAdjustmentRepository ??= new BaseRepository<StockAdjustment>(_context);
    public IBaseRepository<StockAdjustmentLine> StockAdjustmentLineRepository =>
       _stockAdjustmentLineRepository ??= new BaseRepository<StockAdjustmentLine>(_context);
    public IBaseRepository<UserStatus> UserStatusRepository =>
       _userStatusRepository ??= new BaseRepository<UserStatus>(_context);
    public IBaseRepository<TenantStatus> TenantStatusRepository =>
       _tenantStatusRepository ??= new BaseRepository<TenantStatus>(_context);
    public IBaseRepository<Industry> IndustryRepository =>
       _industryRepository ??= new BaseRepository<Industry>(_context);
    public IBaseRepository<Currency> CurrencyRepository =>
       _currencyRepository ??= new BaseRepository<Currency>(_context);
    public IBaseRepository<Country> CountryRepository =>
       _countryRepository ??= new BaseRepository<Country>(_context);
    public IBaseRepository<SubscriptionPlan> SubscriptionPlanRepository =>
       _subscriptionPlanRepository ??= new BaseRepository<SubscriptionPlan>(_context);
    public IBaseRepository<RequestStatus> RequestStatusRepository =>
       _requestStatusRepository ??= new BaseRepository<RequestStatus>(_context);
    public IBaseRepository<RequestPriority> RequestPriorityRepository =>
       _requestPriorityRepository ??= new BaseRepository<RequestPriority>(_context);
    public IBaseRepository<PurchaseOrderStatus> PurchaseOrderStatusRepository =>
       _purchaseOrderStatusRepository ??= new BaseRepository<PurchaseOrderStatus>(_context);
    public IBaseRepository<PaymentTerm> PaymentTermRepository =>
       _paymentTermRepository ??= new BaseRepository<PaymentTerm>(_context);
    public IBaseRepository<SupplierStatus> SupplierStatusRepository =>
       _supplierStatusRepository ??= new BaseRepository<SupplierStatus>(_context);
    public IBaseRepository<TransactionType> TransactionTypeRepository =>
       _transactionTypeRepository ??= new BaseRepository<TransactionType>(_context);
    public IBaseRepository<AdjustmentReason> AdjustmentReasonRepository =>
       _adjustmentReasonRepository ??= new BaseRepository<AdjustmentReason>(_context);

    public async Task BaseCommit() => await _context.BaseSaveChangesAsync();

    public async Task SaveChangesAsync() => await _context.SaveChangesAsync();

    public IDbContextTransaction BeginTransaction() => _context.Database.BeginTransaction();
    public ApplicationDbContext Context => _context;
}
