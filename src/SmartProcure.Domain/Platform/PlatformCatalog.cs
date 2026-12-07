using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Platform;

/// <summary>
/// The code-side source of the platform catalog (spec 7.3: "generated from code constants"). The deployment seeder
/// adds anything here that is missing from the database and never removes rows, so a permission that disappears from
/// code stays granted until a migration retires it on purpose.
/// Plans, limits and features are only inserted when missing: platform admins may change them afterwards.
/// </summary>
public static class PlatformCatalog
{
    public static class Modules
    {
        public const string Organization = "Organization";
        public const string Catalog = "Catalog";
        public const string Suppliers = "Suppliers";
        public const string Procurement = "Procurement";
        public const string Inventory = "Inventory";
        public const string Reporting = "Reporting";
        public const string Platform = "Platform";
    }

    public sealed record ModuleSpec(string Code, string English, string Arabic, bool IsCore);

    public static readonly IReadOnlyList<ModuleSpec> AllModules =
    [
        new(Modules.Organization, "Organization", "المنظمة", IsCore: true),
        new(Modules.Catalog, "Catalog", "الكتالوج", IsCore: true),
        new(Modules.Suppliers, "Suppliers", "الموردون", IsCore: false),
        new(Modules.Procurement, "Procurement", "المشتريات", IsCore: false),
        new(Modules.Inventory, "Inventory", "المخزون", IsCore: false),
        new(Modules.Reporting, "Reporting", "التقارير", IsCore: false),
        new(Modules.Platform, "Platform administration", "إدارة المنصة", IsCore: true),
    ];

    /// <summary>Module.Resource.Action. Actions: View, Create, Edit, Delete, Submit, Approve, Reject, Export, Manage.</summary>
    public static class Permissions
    {
        public const string OrganizationSettingsManage = "Organization.Settings.Manage";
        public const string OrganizationBranchView = "Organization.Branch.View";
        public const string OrganizationBranchManage = "Organization.Branch.Manage";
        public const string OrganizationWarehouseManage = "Organization.Warehouse.Manage";
        public const string OrganizationUserView = "Organization.User.View";
        public const string OrganizationUserManage = "Organization.User.Manage";
        public const string OrganizationRoleManage = "Organization.Role.Manage";
        public const string OrganizationModuleManage = "Organization.Module.Manage";

        public const string CatalogProductView = "Catalog.Product.View";
        public const string CatalogProductCreate = "Catalog.Product.Create";
        public const string CatalogProductEdit = "Catalog.Product.Edit";
        public const string CatalogProductDelete = "Catalog.Product.Delete";
        public const string CatalogCategoryManage = "Catalog.Category.Manage";
        public const string CatalogUnitManage = "Catalog.Unit.Manage";

        public const string SuppliersSupplierView = "Suppliers.Supplier.View";
        public const string SuppliersSupplierCreate = "Suppliers.Supplier.Create";
        public const string SuppliersSupplierEdit = "Suppliers.Supplier.Edit";
        public const string SuppliersSupplierDelete = "Suppliers.Supplier.Delete";
        public const string SuppliersPriceEdit = "Suppliers.Price.Edit";

        public const string ProcurementRequestView = "Procurement.Request.View";
        public const string ProcurementRequestCreate = "Procurement.Request.Create";
        public const string ProcurementRequestSubmit = "Procurement.Request.Submit";
        public const string ProcurementRequestApprove = "Procurement.Request.Approve";
        public const string ProcurementRequestReject = "Procurement.Request.Reject";
        public const string ProcurementRequestTypeManage = "Procurement.RequestType.Manage";
        public const string ProcurementWorkflowManage = "Procurement.Workflow.Manage";
        public const string ProcurementPurchaseOrderView = "Procurement.PurchaseOrder.View";
        public const string ProcurementPurchaseOrderCreate = "Procurement.PurchaseOrder.Create";
        public const string ProcurementPurchaseOrderApprove = "Procurement.PurchaseOrder.Approve";
        public const string ProcurementPurchaseOrderExport = "Procurement.PurchaseOrder.Export";

        public const string InventoryStockView = "Inventory.Stock.View";
        public const string InventoryReceiptCreate = "Inventory.Receipt.Create";
        public const string InventoryIssueCreate = "Inventory.Issue.Create";
        public const string InventoryTransferCreate = "Inventory.Transfer.Create";
        public const string InventoryAdjustmentCreate = "Inventory.Adjustment.Create";
        public const string InventoryAdjustmentApprove = "Inventory.Adjustment.Approve";
        public const string InventoryCountManage = "Inventory.Count.Manage";

        public const string ReportingReportView = "Reporting.Report.View";
        public const string ReportingReportExport = "Reporting.Report.Export";

        public const string PlatformTenantManage = "Platform.Tenant.Manage";
        public const string PlatformPlanManage = "Platform.Plan.Manage";
        public const string PlatformTemplateManage = "Platform.Template.Manage";
        public const string PlatformSupportView = "Platform.Support.View";
    }

    /// <summary>Every permission constant above, read by reflection so a new constant can never be forgotten.</summary>
    public static readonly IReadOnlyList<string> AllPermissions = typeof(Permissions)
        .GetFields()
        .Where(f => f.IsLiteral && f.FieldType == typeof(string))
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToList();

    public static bool IsPlatformPermission(string code) => code.StartsWith(Modules.Platform + ".", StringComparison.Ordinal);

    public static class Limits
    {
        public const string Users = "Users";
        public const string Branches = "Branches";
        public const string Warehouses = "Warehouses";
        public const string StorageMb = "StorageMb";
    }

    public sealed record PlanSpec(string Code, string English, string Arabic, int TrialDays,
        IReadOnlyDictionary<string, int> Limits, IReadOnlyList<string> ModuleCodes);

    private static readonly string[] CoreModules = [Modules.Organization, Modules.Catalog];

    /// <summary>Starting values only: confirm prices, limits and contents with the business before launch.</summary>
    public static readonly IReadOnlyList<PlanSpec> AllPlans =
    [
        new("FreeTrial", "Free trial", "تجربة مجانية", 14,
            new Dictionary<string, int> { [Limits.Users] = 5, [Limits.Branches] = 1, [Limits.Warehouses] = 1, [Limits.StorageMb] = 500 },
            [.. CoreModules, Modules.Suppliers, Modules.Procurement, Modules.Inventory, Modules.Reporting]),
        new("Basic", "Basic", "أساسي", 0,
            new Dictionary<string, int> { [Limits.Users] = 10, [Limits.Branches] = 2, [Limits.Warehouses] = 2, [Limits.StorageMb] = 2_000 },
            [.. CoreModules, Modules.Suppliers, Modules.Procurement]),
        new("Professional", "Professional", "احترافي", 0,
            new Dictionary<string, int> { [Limits.Users] = 50, [Limits.Branches] = 10, [Limits.Warehouses] = 10, [Limits.StorageMb] = 20_000 },
            [.. CoreModules, Modules.Suppliers, Modules.Procurement, Modules.Inventory, Modules.Reporting]),
        new("Enterprise", "Enterprise", "مؤسسات", 0,
            new Dictionary<string, int> { [Limits.Users] = 1_000, [Limits.Branches] = 200, [Limits.Warehouses] = 200, [Limits.StorageMb] = 200_000 },
            [.. CoreModules, Modules.Suppliers, Modules.Procurement, Modules.Inventory, Modules.Reporting]),
    ];

    public sealed record IndustrySpec(string Code, string English, string Arabic);

    public static readonly IReadOnlyList<IndustrySpec> AllIndustries =
    [
        new("Restaurant", "Restaurants and cafés", "المطاعم والمقاهي"),
        new("Retail", "Retail", "التجزئة"),
        new("Construction", "Construction", "المقاولات"),
        new("Healthcare", "Healthcare", "الرعاية الصحية"),
        new("Hospitality", "Hotels and hospitality", "الفنادق والضيافة"),
        new("General", "Other / general", "أخرى / عام"),
    ];

    public static TranslatedText Name(string english, string arabic) =>
        new(new Dictionary<string, string> { ["en"] = english, ["ar"] = arabic });
}
