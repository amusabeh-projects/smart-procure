using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Catalog;

public sealed class ProductCategory : AggregateRoot, ISoftDeletable
{
    private ProductCategory() { }

    public ProductCategory(string code, TranslatedText name, ProductCategory? parent)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        ParentCategoryId = parent?.Id;
        Path = (parent?.Path ?? "/") + Id.ToString("N") + "/";
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public Guid? ParentCategoryId { get; private set; }

    /// <summary>Materialized path ("/rootId/childId/") for subtree queries without recursion.</summary>
    public string Path { get; private set; } = null!;

    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
}

public sealed class UnitOfMeasure : AuditableTenantEntity, ISoftDeletable
{
    private UnitOfMeasure() { }

    public UnitOfMeasure(string code, TranslatedText name, UnitDimension dimension, bool isSystemCopy)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        Dimension = dimension;
        IsSystemCopy = isSystemCopy;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public UnitDimension Dimension { get; private set; }
    public bool IsSystemCopy { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
}

public sealed class Brand : AuditableTenantEntity, ISoftDeletable
{
    private Brand() { }

    public Brand(TranslatedText name)
    {
        Name = name;
        IsActive = true;
    }

    public TranslatedText Name { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
}

public sealed class Product : AggregateRoot, ISoftDeletable
{
    private readonly List<ProductUnitConversion> _conversions = [];

    private Product() { }

    public Product(string sku, TranslatedText name, Guid categoryId, Guid baseUnitId, ProductType type)
    {
        Sku = sku.Trim().ToUpperInvariant();
        Name = name;
        CategoryId = categoryId;
        BaseUnitId = baseUnitId;
        ProductType = type;
        IsActive = true;
        // The base unit always converts to itself with factor 1.
        _conversions.Add(new ProductUnitConversion(Id, baseUnitId, 1m, isPurchaseUnit: true, isIssueUnit: true));
    }

    public string Sku { get; private set; } = null!;
    public string? Barcode { get; private set; }
    public TranslatedText Name { get; private set; } = null!;
    public TranslatedText? Description { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public ProductType ProductType { get; private set; }
    public Guid BaseUnitId { get; private set; }
    public Guid? DefaultPurchaseUnitId { get; private set; }
    public decimal? MinStock { get; private set; }
    public decimal? ReorderQty { get; private set; }
    public bool IsActive { get; private set; }
    public Guid? ImageAttachmentId { get; private set; }
    public string? CustomFieldsJson { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public IReadOnlyCollection<ProductUnitConversion> Conversions => _conversions;

    /// <summary>Adds or changes a unit, e.g. 1 carton = 24 bottles (factor 24 to the base unit).</summary>
    public void SetConversion(Guid unitId, decimal factorToBase, bool isPurchaseUnit, bool isIssueUnit)
    {
        if (unitId == BaseUnitId && factorToBase != 1m)
        {
            throw new DomainException("product.base-factor", "The base unit's factor is always 1.");
        }
        var existing = _conversions.FirstOrDefault(c => c.UnitId == unitId);
        if (existing is null)
        {
            _conversions.Add(new ProductUnitConversion(Id, unitId, factorToBase, isPurchaseUnit, isIssueUnit));
        }
        else
        {
            existing.Change(factorToBase, isPurchaseUnit, isIssueUnit);
        }
    }

    public decimal FactorFor(Guid unitId) =>
        _conversions.FirstOrDefault(c => c.UnitId == unitId)?.FactorToBase
        ?? throw new DomainException("product.unit", "This unit is not configured for the product.");

    public void SetStockRules(decimal? minStock, decimal? reorderQty)
    {
        if (minStock < 0 || reorderQty < 0)
        {
            throw new DomainException("product.stock-rules", "Minimum stock and reorder quantity cannot be negative.");
        }
        MinStock = minStock;
        ReorderQty = reorderQty;
    }

    public void SetBarcode(string? barcode) => Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
    public void Deactivate() => IsActive = false;
}

public sealed class ProductUnitConversion : TenantEntity
{
    private ProductUnitConversion() { }

    internal ProductUnitConversion(Guid productId, Guid unitId, decimal factorToBase, bool isPurchaseUnit, bool isIssueUnit)
    {
        ProductId = productId;
        UnitId = unitId;
        Change(factorToBase, isPurchaseUnit, isIssueUnit);
    }

    public Guid ProductId { get; private set; }
    public Guid UnitId { get; private set; }
    public decimal FactorToBase { get; private set; }
    public bool IsPurchaseUnit { get; private set; }
    public bool IsIssueUnit { get; private set; }

    internal void Change(decimal factorToBase, bool isPurchaseUnit, bool isIssueUnit)
    {
        if (factorToBase <= 0)
        {
            throw new DomainException("conversion.factor", "Conversion factor must be greater than zero.");
        }
        FactorToBase = factorToBase;
        IsPurchaseUnit = isPurchaseUnit;
        IsIssueUnit = isIssueUnit;
    }
}

public sealed class ProductAttributeDefinition : AuditableTenantEntity
{
    private ProductAttributeDefinition() { }

    public ProductAttributeDefinition(Guid? categoryId, string code, TranslatedText name, AttributeDataType dataType, bool isRequired, bool isFilterable)
    {
        CategoryId = categoryId;
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        DataType = dataType;
        IsRequired = isRequired;
        IsFilterable = isFilterable;
    }

    public Guid? CategoryId { get; private set; }
    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public AttributeDataType DataType { get; private set; }
    public string? OptionsJson { get; private set; }
    public bool IsRequired { get; private set; }
    public bool IsFilterable { get; private set; }
}

public sealed class ProductAttributeValue : AuditableTenantEntity
{
    private ProductAttributeValue() { }

    public ProductAttributeValue(Guid productId, Guid attributeDefinitionId)
    {
        ProductId = productId;
        AttributeDefinitionId = attributeDefinitionId;
    }

    public Guid ProductId { get; private set; }
    public Guid AttributeDefinitionId { get; private set; }
    public string? ValueText { get; private set; }
    public decimal? ValueNumber { get; private set; }
    public DateOnly? ValueDate { get; private set; }
    public bool? ValueBool { get; private set; }

    public void SetText(string? value) { Clear(); ValueText = value; }
    public void SetNumber(decimal? value) { Clear(); ValueNumber = value; }
    public void SetDate(DateOnly? value) { Clear(); ValueDate = value; }
    public void SetBool(bool? value) { Clear(); ValueBool = value; }

    private void Clear()
    {
        ValueText = null;
        ValueNumber = null;
        ValueDate = null;
        ValueBool = null;
    }
}
