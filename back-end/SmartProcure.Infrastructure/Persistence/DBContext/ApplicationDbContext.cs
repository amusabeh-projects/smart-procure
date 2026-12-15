using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Entities.Common;
using SmartProcure.Domain.Entities.Lookup;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Infrastructure.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace SmartProcure.Infrastructure.Persistence.DBContext
{
    public class ApplicationDbContext : DbContext
    {
        private readonly ICurrentUserService _currentUserService;
        private static readonly DateTime SeedDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentUserService currentUserService)
            : base(options)
        {
            _currentUserService = currentUserService;
        }

        /// <summary>The signed-in user's organization. 0 when nobody is signed in (sign-in, registration, migrations).</summary>
        public int CurrentTenantId => _currentUserService?.TenantId ?? 0;

        #region DbSets

        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<ProductCategory> ProductCategories { get; set; }
        public DbSet<UnitOfMeasure> UnitsOfMeasure { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<PurchaseRequest> PurchaseRequests { get; set; }
        public DbSet<PurchaseRequestLine> PurchaseRequestLines { get; set; }
        public DbSet<PurchaseRequestAttachment> PurchaseRequestAttachments { get; set; }
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<PurchaseOrderLine> PurchaseOrderLines { get; set; }
        public DbSet<GoodsReceipt> GoodsReceipts { get; set; }
        public DbSet<GoodsReceiptLine> GoodsReceiptLines { get; set; }
        public DbSet<StockBalance> StockBalances { get; set; }
        public DbSet<StockTransaction> StockTransactions { get; set; }
        public DbSet<StockAdjustment> StockAdjustments { get; set; }
        public DbSet<StockAdjustmentLine> StockAdjustmentLines { get; set; }
        public DbSet<UserStatus> UserStatuses { get; set; }
        public DbSet<TenantStatus> TenantStatuses { get; set; }
        public DbSet<Industry> Industries { get; set; }
        public DbSet<Currency> Currencies { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        public DbSet<RequestStatus> RequestStatuses { get; set; }
        public DbSet<RequestPriority> RequestPriorities { get; set; }
        public DbSet<PurchaseOrderStatus> PurchaseOrderStatuses { get; set; }
        public DbSet<PaymentTerm> PaymentTerms { get; set; }
        public DbSet<SupplierStatus> SupplierStatuses { get; set; }
        public DbSet<TransactionType> TransactionTypes { get; set; }
        public DbSet<AdjustmentReason> AdjustmentReasons { get; set; }

        #endregion

        #region Audit, SoftDelete & Tenant

        private void SetAuditData()
        {
            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = DateTime.UtcNow;
                        break;

                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                        break;
                }
            }
        }

        private void SetSoftDeletedData()
        {
            var userId = _currentUserService?.UserId ?? 0;

            foreach (var entry in ChangeTracker.Entries<ISoftDelete>())
            {
                if (entry.Entity.IsDeleted && entry.State == EntityState.Modified)
                {
                    entry.Entity.DeletedBy = userId;
                    entry.Entity.DeletedDate = DateTimeOffset.UtcNow;
                }
            }
        }

        /// <summary>
        /// Stamps the current organization on new rows and refuses to write another organization's rows.
        /// Anonymous flows (registration) set TenantId themselves.
        /// </summary>
        private void SetTenantData()
        {
            var tenantId = CurrentTenantId;

            foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    if (entry.Entity.TenantId == 0)
                        entry.Entity.TenantId = tenantId;

                    if (entry.Entity.TenantId == 0)
                        throw new InvalidOperationException($"{entry.Entity.GetType().Name} has no organization.");
                }

                if ((entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                    && tenantId != 0 && entry.Entity.TenantId != tenantId)
                    throw new UnauthorizedAccessException($"{entry.Entity.GetType().Name} belongs to another organization.");
            }
        }

        private void ApplyGlobalFilters(ModelBuilder builder)
        {
            builder.SetQueryFilterOnAllEntities<ISoftDelete>(p => !p.IsDeleted);
            builder.SetQueryFilterOnAllEntities<ITenantEntity>(p => p.TenantId == CurrentTenantId);
        }

        #endregion

        /// <summary>
        /// No relationship cascades deletes by default (SQL Server rejects multiple cascade paths).
        /// Only the document header → lines relationships configured with OnDelete(Cascade) cascade.
        /// </summary>
        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Conventions.Remove(typeof(CascadeDeleteConvention));
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            #region Relationships

            #region Tenant
            builder.Entity<Tenant>().Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Entity<Tenant>().Property(x => x.Slug).HasMaxLength(63).IsRequired();
            builder.Entity<Tenant>().HasIndex(x => x.Slug).IsUnique();

            foreach (var type in builder.Model.GetEntityTypes()
                .Where(t => typeof(ITenantEntity).IsAssignableFrom(t.ClrType) && t.ClrType != typeof(User))
                .Select(t => t.ClrType).ToList())
            {
                builder.Entity(type).HasOne(typeof(Tenant)).WithMany().HasForeignKey(nameof(ITenantEntity.TenantId));
                builder.Entity(type).HasIndex(nameof(ITenantEntity.TenantId));
            }
            #endregion

            #region User
            builder.Entity<User>().Property(x => x.Email).HasMaxLength(256).IsRequired();
            builder.Entity<User>().Property(x => x.FullName).HasMaxLength(200).IsRequired();
            builder.Entity<User>().HasIndex(x => x.Email).IsUnique();

            builder.Entity<User>()
                .HasOne(u => u.Tenant)
                .WithMany(t => t.Users)
                .HasForeignKey(u => u.TenantId);

            builder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId);
            #endregion

            #region Master data
            builder.Entity<Branch>().Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Entity<Branch>().Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Entity<Branch>().Property(x => x.NameAr).HasMaxLength(200);
            builder.Entity<Branch>().Property(x => x.Address).HasMaxLength(500);
            builder.Entity<Branch>().Property(x => x.Phone).HasMaxLength(50);
            builder.Entity<Branch>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

            builder.Entity<Warehouse>().Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Entity<Warehouse>().Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Entity<Warehouse>().Property(x => x.NameAr).HasMaxLength(200);
            builder.Entity<Warehouse>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

            builder.Entity<Department>().Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Entity<Department>().Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Entity<Department>().Property(x => x.NameAr).HasMaxLength(200);
            builder.Entity<Department>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

            builder.Entity<ProductCategory>().Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Entity<ProductCategory>().Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Entity<ProductCategory>().Property(x => x.NameAr).HasMaxLength(200);
            builder.Entity<ProductCategory>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

            builder.Entity<UnitOfMeasure>().Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Entity<UnitOfMeasure>().Property(x => x.Name).HasMaxLength(100).IsRequired();
            builder.Entity<UnitOfMeasure>().Property(x => x.NameAr).HasMaxLength(100);
            builder.Entity<UnitOfMeasure>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

            builder.Entity<Product>().Property(x => x.Sku).HasMaxLength(50).IsRequired();
            builder.Entity<Product>().Property(x => x.Name).HasMaxLength(300).IsRequired();
            builder.Entity<Product>().Property(x => x.NameAr).HasMaxLength(300);
            builder.Entity<Product>().Property(x => x.Description).HasMaxLength(2000);
            builder.Entity<Product>().Property(x => x.Barcode).HasMaxLength(100);
            builder.Entity<Product>().HasIndex(x => new { x.TenantId, x.Sku }).IsUnique().HasFilter("[IsDeleted] = 0");

            builder.Entity<Supplier>().Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Entity<Supplier>().Property(x => x.Name).HasMaxLength(300).IsRequired();
            builder.Entity<Supplier>().Property(x => x.NameAr).HasMaxLength(300);
            builder.Entity<Supplier>().Property(x => x.ContactPerson).HasMaxLength(200);
            builder.Entity<Supplier>().Property(x => x.Email).HasMaxLength(256);
            builder.Entity<Supplier>().Property(x => x.Phone).HasMaxLength(50);
            builder.Entity<Supplier>().Property(x => x.TaxNumber).HasMaxLength(50);
            builder.Entity<Supplier>().Property(x => x.Address).HasMaxLength(500);
            builder.Entity<Supplier>().Property(x => x.Notes).HasMaxLength(2000);
            builder.Entity<Supplier>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
            #endregion

            #region Documents
            builder.Entity<PurchaseRequest>().Property(x => x.Number).HasMaxLength(30).IsRequired();
            builder.Entity<PurchaseRequest>().HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
            builder.Entity<PurchaseOrder>().Property(x => x.Number).HasMaxLength(30).IsRequired();
            builder.Entity<PurchaseOrder>().HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
            builder.Entity<GoodsReceipt>().Property(x => x.Number).HasMaxLength(30).IsRequired();
            builder.Entity<GoodsReceipt>().HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
            builder.Entity<StockAdjustment>().Property(x => x.Number).HasMaxLength(30).IsRequired();
            builder.Entity<StockAdjustment>().HasIndex(x => new { x.TenantId, x.Number }).IsUnique();

            builder.Entity<PurchaseRequestLine>()
                .HasOne(x => x.PurchaseRequest)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.PurchaseRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PurchaseRequestAttachment>()
                .HasOne(x => x.PurchaseRequest)
                .WithMany(x => x.Attachments)
                .HasForeignKey(x => x.PurchaseRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PurchaseOrderLine>()
                .HasOne(x => x.PurchaseOrder)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<GoodsReceiptLine>()
                .HasOne(x => x.GoodsReceipt)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.GoodsReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StockAdjustmentLine>()
                .HasOne(x => x.StockAdjustment)
                .WithMany(x => x.Lines)
                .HasForeignKey(x => x.StockAdjustmentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StockBalance>().Property(x => x.RowVersion).IsRowVersion();
            builder.Entity<StockBalance>().HasIndex(x => new { x.TenantId, x.WarehouseId, x.ProductId }).IsUnique();
            builder.Entity<StockTransaction>().HasIndex(x => new { x.TenantId, x.ProductId, x.CreatedAt });
            #endregion

            #endregion

            #region Conventions
            // SQL Server rejects multiple cascade paths: every relationship restricts deletes,
            // except a document header deleting its own lines/attachments (configured above).
            var cascades = new HashSet<(Type Child, Type Parent)>
            {
                (typeof(PurchaseRequestLine), typeof(PurchaseRequest)),
                (typeof(PurchaseRequestAttachment), typeof(PurchaseRequest)),
                (typeof(PurchaseOrderLine), typeof(PurchaseOrder)),
                (typeof(GoodsReceiptLine), typeof(GoodsReceipt)),
                (typeof(StockAdjustmentLine), typeof(StockAdjustment))
            };

            foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys())
                .Where(fk => !fk.IsOwnership
                    && !cascades.Contains((fk.DeclaringEntityType.ClrType, fk.PrincipalEntityType.ClrType))))
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }

            foreach (var property in builder.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(4);
            }
            #endregion

            #region Seed
            builder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Owner", NameAr = "مالك", CreatedAt = SeedDate, UpdatedAt = SeedDate },
                new Role { Id = 2, Name = "Admin", NameAr = "مدير النظام", CreatedAt = SeedDate, UpdatedAt = SeedDate },
                new Role { Id = 3, Name = "Purchaser", NameAr = "مشتريات", CreatedAt = SeedDate, UpdatedAt = SeedDate },
                new Role { Id = 4, Name = "Approver", NameAr = "معتمد", CreatedAt = SeedDate, UpdatedAt = SeedDate },
                new Role { Id = 5, Name = "Storekeeper", NameAr = "أمين مستودع", CreatedAt = SeedDate, UpdatedAt = SeedDate },
                new Role { Id = 6, Name = "Requester", NameAr = "مقدم طلب", CreatedAt = SeedDate, UpdatedAt = SeedDate });

            builder.Entity<UserStatus>().HasData(
                new UserStatus { Id = 1, Name = "Active", NameAr = "نشط" },
                new UserStatus { Id = 2, Name = "Inactive", NameAr = "غير نشط" });

            builder.Entity<TenantStatus>().HasData(
                new TenantStatus { Id = 1, Name = "Trial", NameAr = "تجريبي" },
                new TenantStatus { Id = 2, Name = "Active", NameAr = "نشط" },
                new TenantStatus { Id = 3, Name = "Suspended", NameAr = "موقوف" });

            builder.Entity<Industry>().HasData(
                new Industry { Id = 1, Name = "Restaurant", NameAr = "المطاعم والمقاهي" },
                new Industry { Id = 2, Name = "Retail", NameAr = "التجزئة" },
                new Industry { Id = 3, Name = "Construction", NameAr = "المقاولات" },
                new Industry { Id = 4, Name = "Healthcare", NameAr = "الرعاية الصحية" },
                new Industry { Id = 5, Name = "Hospitality", NameAr = "الفنادق والضيافة" },
                new Industry { Id = 6, Name = "General", NameAr = "أخرى" });

            builder.Entity<Currency>().HasData(
                new Currency { Id = 1, Name = "Saudi Riyal", NameAr = "ريال سعودي", Code = "SAR" },
                new Currency { Id = 2, Name = "UAE Dirham", NameAr = "درهم إماراتي", Code = "AED" },
                new Currency { Id = 3, Name = "Kuwaiti Dinar", NameAr = "دينار كويتي", Code = "KWD" },
                new Currency { Id = 4, Name = "Bahraini Dinar", NameAr = "دينار بحريني", Code = "BHD" },
                new Currency { Id = 5, Name = "Qatari Riyal", NameAr = "ريال قطري", Code = "QAR" },
                new Currency { Id = 6, Name = "Omani Rial", NameAr = "ريال عماني", Code = "OMR" },
                new Currency { Id = 7, Name = "Egyptian Pound", NameAr = "جنيه مصري", Code = "EGP" },
                new Currency { Id = 8, Name = "Jordanian Dinar", NameAr = "دينار أردني", Code = "JOD" },
                new Currency { Id = 9, Name = "US Dollar", NameAr = "دولار أمريكي", Code = "USD" },
                new Currency { Id = 10, Name = "Euro", NameAr = "يورو", Code = "EUR" },
                new Currency { Id = 11, Name = "British Pound", NameAr = "جنيه إسترليني", Code = "GBP" });

            builder.Entity<Country>().HasData(
                new Country { Id = 1, Name = "Saudi Arabia", NameAr = "المملكة العربية السعودية", Code = "SA", CurrencyId = 1 },
                new Country { Id = 2, Name = "United Arab Emirates", NameAr = "الإمارات العربية المتحدة", Code = "AE", CurrencyId = 2 },
                new Country { Id = 3, Name = "Kuwait", NameAr = "الكويت", Code = "KW", CurrencyId = 3 },
                new Country { Id = 4, Name = "Bahrain", NameAr = "البحرين", Code = "BH", CurrencyId = 4 },
                new Country { Id = 5, Name = "Qatar", NameAr = "قطر", Code = "QA", CurrencyId = 5 },
                new Country { Id = 6, Name = "Oman", NameAr = "عُمان", Code = "OM", CurrencyId = 6 },
                new Country { Id = 7, Name = "Egypt", NameAr = "مصر", Code = "EG", CurrencyId = 7 },
                new Country { Id = 8, Name = "Jordan", NameAr = "الأردن", Code = "JO", CurrencyId = 8 },
                new Country { Id = 9, Name = "United States", NameAr = "الولايات المتحدة", Code = "US", CurrencyId = 9 },
                new Country { Id = 10, Name = "Germany", NameAr = "ألمانيا", Code = "DE", CurrencyId = 10 },
                new Country { Id = 11, Name = "United Kingdom", NameAr = "المملكة المتحدة", Code = "GB", CurrencyId = 11 });

            builder.Entity<SubscriptionPlan>().HasData(
                new SubscriptionPlan { Id = 1, Name = "Free Trial", NameAr = "تجربة مجانية", MaxUsers = 5, MaxBranches = 1, MaxWarehouses = 2 },
                new SubscriptionPlan { Id = 2, Name = "Basic", NameAr = "أساسية", MaxUsers = 10, MaxBranches = 2, MaxWarehouses = 4 },
                new SubscriptionPlan { Id = 3, Name = "Professional", NameAr = "احترافية", MaxUsers = 50, MaxBranches = 10, MaxWarehouses = 20 },
                new SubscriptionPlan { Id = 4, Name = "Enterprise", NameAr = "مؤسسات", MaxUsers = 1000, MaxBranches = 200, MaxWarehouses = 500 });

            builder.Entity<RequestStatus>().HasData(
                new RequestStatus { Id = 1, Name = "Draft", NameAr = "مسودة" },
                new RequestStatus { Id = 2, Name = "Submitted", NameAr = "مُرسل" },
                new RequestStatus { Id = 3, Name = "Approved", NameAr = "معتمد" },
                new RequestStatus { Id = 4, Name = "Rejected", NameAr = "مرفوض" },
                new RequestStatus { Id = 5, Name = "Cancelled", NameAr = "ملغى" },
                new RequestStatus { Id = 6, Name = "Ordered", NameAr = "تم الطلب" });

            builder.Entity<RequestPriority>().HasData(
                new RequestPriority { Id = 1, Name = "Low", NameAr = "منخفضة" },
                new RequestPriority { Id = 2, Name = "Normal", NameAr = "عادية" },
                new RequestPriority { Id = 3, Name = "High", NameAr = "عالية" },
                new RequestPriority { Id = 4, Name = "Urgent", NameAr = "عاجلة" });

            builder.Entity<PurchaseOrderStatus>().HasData(
                new PurchaseOrderStatus { Id = 1, Name = "Draft", NameAr = "مسودة" },
                new PurchaseOrderStatus { Id = 2, Name = "Issued", NameAr = "صادر" },
                new PurchaseOrderStatus { Id = 3, Name = "Partially Received", NameAr = "مستلم جزئيًا" },
                new PurchaseOrderStatus { Id = 4, Name = "Received", NameAr = "مستلم" },
                new PurchaseOrderStatus { Id = 5, Name = "Cancelled", NameAr = "ملغى" });

            builder.Entity<PaymentTerm>().HasData(
                new PaymentTerm { Id = 1, Name = "Cash", NameAr = "نقدًا" },
                new PaymentTerm { Id = 2, Name = "Net 15", NameAr = "15 يومًا" },
                new PaymentTerm { Id = 3, Name = "Net 30", NameAr = "30 يومًا" },
                new PaymentTerm { Id = 4, Name = "Net 60", NameAr = "60 يومًا" });

            builder.Entity<SupplierStatus>().HasData(
                new SupplierStatus { Id = 1, Name = "Active", NameAr = "نشط" },
                new SupplierStatus { Id = 2, Name = "Blocked", NameAr = "محظور" });

            builder.Entity<TransactionType>().HasData(
                new TransactionType { Id = 1, Name = "Goods Receipt", NameAr = "استلام بضاعة" },
                new TransactionType { Id = 2, Name = "Adjustment In", NameAr = "تسوية زيادة" },
                new TransactionType { Id = 3, Name = "Adjustment Out", NameAr = "تسوية نقص" });

            builder.Entity<AdjustmentReason>().HasData(
                new AdjustmentReason { Id = 1, Name = "Damaged", NameAr = "تالف" },
                new AdjustmentReason { Id = 2, Name = "Expired", NameAr = "منتهي الصلاحية" },
                new AdjustmentReason { Id = 3, Name = "Count Correction", NameAr = "تصحيح جرد" },
                new AdjustmentReason { Id = 4, Name = "Other", NameAr = "أخرى" });
            #endregion

            ApplyGlobalFilters(builder);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = new())
        {
            SetAuditData();
            SetSoftDeletedData();
            SetTenantData();
            return await base.SaveChangesAsync(cancellationToken);
        }

        public async Task<int> BaseSaveChangesAsync(CancellationToken cancellationToken = new())
        {
            SetAuditData();
            SetTenantData();
            return await base.SaveChangesAsync(cancellationToken);
        }
    }
}