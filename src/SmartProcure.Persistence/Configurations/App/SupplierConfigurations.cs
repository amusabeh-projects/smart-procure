using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Suppliers;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

// Phase 2 spec, section 4.4 (supplier schema).

internal sealed class PaymentTermConfig : IEntityTypeConfiguration<PaymentTerm>
{
    public void Configure(EntityTypeBuilder<PaymentTerm> b)
    {
        b.ToTable("PaymentTerms", Schemas.Supplier);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.Property(x => x.DiscountPercent).HasPrecision(9, 4);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_PaymentTerms_TenantId_Code");
        b.HasJsonCheck("PaymentTerms", nameof(PaymentTerm.Name));
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_PaymentTerms_DueDays", "[DueDays] >= 0");
            t.HasCheckConstraint("CK_PaymentTerms_Discount",
                "([DiscountPercent] IS NULL AND [DiscountDays] IS NULL) OR " +
                "([DiscountPercent] BETWEEN 0 AND 100 AND [DiscountDays] BETWEEN 0 AND [DueDays])");
        });
    }
}

internal sealed class SupplierConfig : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b)
    {
        b.ToTable("Suppliers", Schemas.Supplier);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.TaxNumber).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Phone).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Property(x => x.CustomFieldsJson).HasColumnName("CustomFields").IsJson();

        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_Suppliers_TenantId_Code");
        b.HasIndex(x => new { x.TenantId, x.SupplierAccountId }).HasDatabaseName("IX_Suppliers_TenantId_SupplierAccountId");
        b.HasIndex(x => new { x.TenantId, x.Status }).HasDatabaseName("IX_Suppliers_TenantId_Status");

        b.HasOne<PaymentTerm>().WithMany().HasForeignKey(x => x.PaymentTermId).OnDelete(DeleteBehavior.NoAction);
        // SupplierAccountId -> identity.SupplierAccounts: cross-context FK, added when that table exists.

        b.HasMany(x => x.Contacts).WithOne().HasForeignKey(c => c.SupplierId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Contacts).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.HasMany(x => x.Documents).WithOne().HasForeignKey(d => d.SupplierId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Documents).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasEnumCheck<Supplier, SupplierStatus>("Suppliers", nameof(Supplier.Status));
        b.HasJsonCheck("Suppliers", nameof(Supplier.NameTranslations), "CustomFields");
    }
}

internal sealed class SupplierContactConfig : IEntityTypeConfiguration<SupplierContact>
{
    public void Configure(EntityTypeBuilder<SupplierContact> b)
    {
        b.ToTable("SupplierContacts", Schemas.Supplier);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Name).HasMaxLength(150);
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Phone).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.Role).HasMaxLength(100);
        // "One primary contact per supplier" is enforced by the Supplier aggregate, not a filtered
        // unique index: switching the primary updates two rows, and SQL Server checks each UPDATE alone.
        b.HasIndex(x => new { x.TenantId, x.SupplierId }).HasDatabaseName("IX_SupplierContacts_TenantId_SupplierId");
    }
}

internal sealed class SupplierDocumentConfig : IEntityTypeConfiguration<SupplierDocument>
{
    public void Configure(EntityTypeBuilder<SupplierDocument> b)
    {
        b.ToTable("SupplierDocuments", Schemas.Supplier);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.DocumentType).HasMaxLength(50).IsUnicode(false);
        // AttachmentId -> common.Attachments: FK added with the common schema.
        b.HasIndex(x => new { x.TenantId, x.SupplierId }).HasDatabaseName("IX_SupplierDocuments_TenantId_SupplierId");
        b.HasIndex(x => new { x.TenantId, x.ExpiresAt }).HasDatabaseName("IX_SupplierDocuments_TenantId_ExpiresAt");
    }
}

internal sealed class SupplierProductConfig : IEntityTypeConfiguration<SupplierProduct>
{
    public void Configure(EntityTypeBuilder<SupplierProduct> b)
    {
        b.ToTable("SupplierProducts", Schemas.Supplier);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.SupplierSku).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.UnitPrice).HasPrecision(19, 4);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.Ignore(x => x.Price);

        b.HasIndex(x => new { x.TenantId, x.SupplierId, x.ProductId, x.PurchaseUnitId }).IsUnique()
            .HasDatabaseName("UX_SupplierProducts_TenantId_SupplierId_ProductId_PurchaseUnitId");
        b.HasIndex(x => new { x.TenantId, x.ProductId }).IsUnique().HasFilter("[IsPreferred] = 1")
            .HasDatabaseName("UX_SupplierProducts_TenantId_ProductId_Preferred");

        b.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.PurchaseUnitId).OnDelete(DeleteBehavior.NoAction);

        b.HasMany(x => x.PriceHistory).WithOne().HasForeignKey(h => h.SupplierProductId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.PriceHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_SupplierProducts_UnitPrice", "[UnitPrice] >= 0");
            t.HasCheckConstraint("CK_SupplierProducts_Terms", "([LeadTimeDays] IS NULL OR [LeadTimeDays] >= 0) AND ([MinOrderQty] IS NULL OR [MinOrderQty] >= 0)");
            t.HasCheckConstraint("CK_SupplierProducts_Validity", "[ValidFrom] IS NULL OR [ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]");
        });
    }
}

internal sealed class SupplierPriceHistoryEntryConfig : IEntityTypeConfiguration<SupplierPriceHistoryEntry>
{
    public void Configure(EntityTypeBuilder<SupplierPriceHistoryEntry> b)
    {
        b.ToTable("SupplierPriceHistory", Schemas.Supplier);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.UnitPrice).HasPrecision(19, 4);
        b.Property(x => x.CurrencyCode).HasMaxLength(3).IsFixedLength().IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.SupplierProductId, x.EffectiveAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("IX_SupplierPriceHistory_TenantId_SupplierProductId_EffectiveAt");
        b.HasEnumCheck<SupplierPriceHistoryEntry, PriceSource>("SupplierPriceHistory", nameof(SupplierPriceHistoryEntry.Source));
        b.ToTable(t => t.HasCheckConstraint("CK_SupplierPriceHistory_UnitPrice", "[UnitPrice] >= 0"));
    }
}
