using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Suppliers;

public enum SupplierStatus : byte
{
    Active = 1,
    OnHold = 2,
    Blocked = 3,
}

public enum PriceSource : byte
{
    Manual = 1,
    Quotation = 2,
    PurchaseOrder = 3,
}

/// <summary>Payment terms offered by suppliers, e.g. "Net 30" or "2% 10, Net 30".</summary>
public sealed class PaymentTerm : AuditableTenantEntity, ISoftDeletable
{
    private PaymentTerm() { }

    public PaymentTerm(string code, TranslatedText name, int dueDays)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        SetTerms(dueDays, null, null);
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public int DueDays { get; private set; }
    public decimal? DiscountPercent { get; private set; }
    public int? DiscountDays { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void SetTerms(int dueDays, decimal? discountPercent, int? discountDays)
    {
        if (dueDays < 0)
        {
            throw new DomainException("payment-term.due-days", "Due days cannot be negative.");
        }
        if (discountPercent.HasValue != discountDays.HasValue)
        {
            throw new DomainException("payment-term.discount", "An early-payment discount needs both a percent and a number of days.");
        }
        if (discountPercent is < 0m or > 100m || discountDays < 0 || discountDays > dueDays)
        {
            throw new DomainException("payment-term.discount-range", "Discount must be 0–100% and its days within the due days.");
        }
        DueDays = dueDays;
        DiscountPercent = discountPercent;
        DiscountDays = discountDays;
    }
}

/// <summary>
/// A supplier as this tenant knows it. Each tenant owns its own record, even when the same real
/// company supplies several tenants; the optional SupplierAccountId links to the shared portal login.
/// </summary>
public sealed class Supplier : AggregateRoot, ISoftDeletable
{
    private readonly List<SupplierContact> _contacts = [];
    private readonly List<SupplierDocument> _documents = [];

    private Supplier() { }

    public Supplier(string code, string name, string currencyCode)
    {
        Code = code.Trim().ToUpperInvariant();
        Rename(name, null);
        ChangeCurrency(currencyCode);
        Status = SupplierStatus.Active;
    }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public TranslatedText? NameTranslations { get; private set; }
    public string? TaxNumber { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public Guid? PaymentTermId { get; private set; }

    /// <summary>Link to identity.SupplierAccounts (portal login). Set when the supplier accepts an invitation.</summary>
    public Guid? SupplierAccountId { get; private set; }

    public SupplierStatus Status { get; private set; }
    public string? CustomFieldsJson { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public IReadOnlyCollection<SupplierContact> Contacts => _contacts;
    public IReadOnlyCollection<SupplierDocument> Documents => _documents;

    public bool CanReceiveOrders => Status == SupplierStatus.Active;

    public void Rename(string name, TranslatedText? translations)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("supplier.name", "Supplier name is required.");
        }
        Name = name.Trim();
        NameTranslations = translations;
    }

    public void ChangeCurrency(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
        {
            throw new DomainException("supplier.currency", "Currency must be a 3-letter ISO 4217 code.");
        }
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
    }

    public void SetContactDetails(string? taxNumber, string? email, string? phone)
    {
        TaxNumber = Clean(taxNumber);
        Email = Clean(email)?.ToLowerInvariant();
        Phone = Clean(phone);
    }

    public void SetPaymentTerm(Guid? paymentTermId) => PaymentTermId = paymentTermId;

    public void LinkPortalAccount(Guid supplierAccountId) => SupplierAccountId = supplierAccountId;

    public void Activate() => Status = SupplierStatus.Active;
    public void PutOnHold() => Status = SupplierStatus.OnHold;
    public void Block() => Status = SupplierStatus.Blocked;

    public SupplierContact AddContact(string name, string? email, string? phone, string? role, bool isPrimary)
    {
        if (isPrimary)
        {
            foreach (var existing in _contacts) existing.SetPrimary(false);
        }
        var contact = new SupplierContact(Id, name, email, phone, role, isPrimary || _contacts.Count == 0);
        _contacts.Add(contact);
        return contact;
    }

    public void MakePrimaryContact(Guid contactId)
    {
        var target = _contacts.FirstOrDefault(c => c.Id == contactId)
            ?? throw new DomainException("supplier.contact-missing", "Contact not found for this supplier.");
        foreach (var contact in _contacts) contact.SetPrimary(contact == target);
    }

    public SupplierDocument AddDocument(string documentType, Guid attachmentId, DateOnly? expiresAt)
    {
        var document = new SupplierDocument(Id, documentType, attachmentId, expiresAt);
        _documents.Add(document);
        return document;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class SupplierContact : AuditableTenantEntity
{
    private SupplierContact() { }

    internal SupplierContact(Guid supplierId, string name, string? email, string? phone, string? role, bool isPrimary)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("supplier-contact.name", "Contact name is required.");
        }
        SupplierId = supplierId;
        Name = name.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        Role = string.IsNullOrWhiteSpace(role) ? null : role.Trim();
        IsPrimary = isPrimary;
    }

    public Guid SupplierId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? Role { get; private set; }
    public bool IsPrimary { get; private set; }

    internal void SetPrimary(bool isPrimary) => IsPrimary = isPrimary;
}

/// <summary>A compliance document (licence, certificate, contract) held for a supplier.</summary>
public sealed class SupplierDocument : AuditableTenantEntity
{
    private SupplierDocument() { }

    internal SupplierDocument(Guid supplierId, string documentType, Guid attachmentId, DateOnly? expiresAt)
    {
        if (string.IsNullOrWhiteSpace(documentType))
        {
            throw new DomainException("supplier-document.type", "Document type is required.");
        }
        SupplierId = supplierId;
        DocumentType = documentType.Trim().ToUpperInvariant();
        AttachmentId = attachmentId;
        ExpiresAt = expiresAt;
    }

    public Guid SupplierId { get; private set; }

    /// <summary>Tenant-defined code, e.g. TRADE-LICENCE, VAT-CERT, CONTRACT.</summary>
    public string DocumentType { get; private set; } = null!;

    /// <summary>common.Attachments row (FK added with the common schema).</summary>
    public Guid AttachmentId { get; private set; }

    public DateOnly? ExpiresAt { get; private set; }

    public bool IsExpiredOn(DateOnly date) => ExpiresAt is { } expiry && expiry < date;
}

/// <summary>
/// What a supplier charges for a product in a given purchase unit. Every price change appends a
/// SupplierPriceHistoryEntry, so the full price history survives (Phase 1 decision 9).
/// </summary>
public sealed class SupplierProduct : AggregateRoot
{
    private readonly List<SupplierPriceHistoryEntry> _priceHistory = [];

    private SupplierProduct() { }

    public SupplierProduct(Guid supplierId, Guid productId, Guid purchaseUnitId, decimal unitPrice, string currencyCode, DateTime effectiveAt)
    {
        SupplierId = supplierId;
        ProductId = productId;
        PurchaseUnitId = purchaseUnitId;
        ChangePrice(unitPrice, currencyCode, effectiveAt, PriceSource.Manual, null);
    }

    public Guid SupplierId { get; private set; }
    public Guid ProductId { get; private set; }
    public string? SupplierSku { get; private set; }
    public Guid PurchaseUnitId { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public int? LeadTimeDays { get; private set; }
    public decimal? MinOrderQty { get; private set; }
    public bool IsPreferred { get; private set; }
    public DateOnly? ValidFrom { get; private set; }
    public DateOnly? ValidTo { get; private set; }

    public IReadOnlyCollection<SupplierPriceHistoryEntry> PriceHistory => _priceHistory;

    public Money Price => new(UnitPrice, CurrencyCode);

    /// <summary>Records a new price. A call with the same price and currency is ignored.</summary>
    public void ChangePrice(decimal unitPrice, string currencyCode, DateTime effectiveAt, PriceSource source, Guid? sourceDocumentId)
    {
        var price = new Money(unitPrice, currencyCode); // validates currency and rounds to 4 places
        if (price.Amount < 0)
        {
            throw new DomainException("supplier-product.price", "Unit price cannot be negative.");
        }
        if (_priceHistory.Count > 0 && price.Amount == UnitPrice && price.CurrencyCode == CurrencyCode)
        {
            return;
        }
        UnitPrice = price.Amount;
        CurrencyCode = price.CurrencyCode;
        _priceHistory.Add(new SupplierPriceHistoryEntry(Id, price.Amount, price.CurrencyCode, effectiveAt, source, sourceDocumentId));
    }

    public void SetTerms(string? supplierSku, int? leadTimeDays, decimal? minOrderQty, DateOnly? validFrom, DateOnly? validTo)
    {
        if (leadTimeDays < 0 || minOrderQty < 0)
        {
            throw new DomainException("supplier-product.terms", "Lead time and minimum order quantity cannot be negative.");
        }
        if (validFrom.HasValue && validTo.HasValue && validTo < validFrom)
        {
            throw new DomainException("supplier-product.validity", "Valid-to must not be before valid-from.");
        }
        SupplierSku = string.IsNullOrWhiteSpace(supplierSku) ? null : supplierSku.Trim();
        LeadTimeDays = leadTimeDays;
        MinOrderQty = minOrderQty;
        ValidFrom = validFrom;
        ValidTo = validTo;
    }

    /// <summary>
    /// Only one preferred supplier per product (filtered unique index). To switch, clear the previous
    /// preferred row and save first, then mark the new one: SQL Server checks each UPDATE on its own.
    /// </summary>
    public void MarkPreferred() => IsPreferred = true;
    public void ClearPreferred() => IsPreferred = false;

    public bool IsValidOn(DateOnly date) =>
        (ValidFrom is null || ValidFrom <= date) && (ValidTo is null || ValidTo >= date);
}

/// <summary>Append-only price record. Never updated or deleted (app_tenant is denied UPDATE/DELETE).</summary>
[NotAudited] // append-only price history
public sealed class SupplierPriceHistoryEntry : TenantEntity
{
    private SupplierPriceHistoryEntry() { }

    internal SupplierPriceHistoryEntry(Guid supplierProductId, decimal unitPrice, string currencyCode, DateTime effectiveAt, PriceSource source, Guid? sourceDocumentId)
    {
        SupplierProductId = supplierProductId;
        UnitPrice = unitPrice;
        CurrencyCode = currencyCode;
        EffectiveAt = effectiveAt;
        Source = source;
        SourceDocumentId = sourceDocumentId;
    }

    public Guid SupplierProductId { get; private set; }
    public decimal UnitPrice { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public DateTime EffectiveAt { get; private set; }
    public PriceSource Source { get; private set; }
    public Guid? SourceDocumentId { get; private set; }
}
