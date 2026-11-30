using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Persistence.Conventions;

namespace SmartProcure.Persistence.Configurations.App;

internal sealed class ProductCategoryConfig : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> b)
    {
        b.ToTable("ProductCategories", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(30).IsUnicode(false);
        b.Property(x => x.Path).HasMaxLength(900).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_ProductCategories_TenantId_Code");
        b.HasIndex(x => new { x.TenantId, x.Path }).HasDatabaseName("IX_ProductCategories_TenantId_Path");
        b.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.ParentCategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasJsonCheck("ProductCategories", nameof(ProductCategory.Name));
    }
}

internal sealed class UnitOfMeasureConfig : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> b)
    {
        b.ToTable("UnitsOfMeasure", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(20).IsUnicode(false);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasDatabaseName("UX_UnitsOfMeasure_TenantId_Code");
        b.HasEnumCheck<UnitOfMeasure, UnitDimension>("UnitsOfMeasure", nameof(UnitOfMeasure.Dimension));
        b.HasJsonCheck("UnitsOfMeasure", nameof(UnitOfMeasure.Name));
    }
}

internal sealed class BrandConfig : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> b)
    {
        b.ToTable("Brands", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => new { x.TenantId, x.IsActive }).HasDatabaseName("IX_Brands_TenantId_IsActive");
        b.HasJsonCheck("Brands", nameof(Brand.Name));
    }
}

internal sealed class ProductConfig : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("Products", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Sku).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.Barcode).HasMaxLength(64).IsUnicode(false);
        b.Property(x => x.CustomFieldsJson).HasColumnName("CustomFields").IsJson();

        b.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique().HasDatabaseName("UX_Products_TenantId_Sku");
        b.HasIndex(x => new { x.TenantId, x.Barcode }).IsUnique().HasFilter("[Barcode] IS NOT NULL").HasDatabaseName("UX_Products_TenantId_Barcode");
        b.HasIndex(x => new { x.TenantId, x.CategoryId, x.IsActive }).HasDatabaseName("IX_Products_TenantId_CategoryId_IsActive");

        b.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<Brand>().WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.BaseUnitId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.DefaultPurchaseUnitId).OnDelete(DeleteBehavior.NoAction);

        b.HasMany(x => x.Conversions).WithOne().HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.Navigation(x => x.Conversions).UsePropertyAccessMode(PropertyAccessMode.Field);

        b.HasEnumCheck<Product, ProductType>("Products", nameof(Product.ProductType));
        b.HasJsonCheck("Products", nameof(Product.Name), nameof(Product.Description), "CustomFields");
        b.ToTable(t => t.HasCheckConstraint("CK_Products_StockRules", "([MinStock] IS NULL OR [MinStock] >= 0) AND ([ReorderQty] IS NULL OR [ReorderQty] >= 0)"));
    }
}

internal sealed class ProductUnitConversionConfig : IEntityTypeConfiguration<ProductUnitConversion>
{
    public void Configure(EntityTypeBuilder<ProductUnitConversion> b)
    {
        b.ToTable("ProductUnitConversions", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.FactorToBase).HasPrecision(18, 6);
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.UnitId }).IsUnique().HasDatabaseName("UX_ProductUnitConversions_TenantId_ProductId_UnitId");
        b.HasOne<UnitOfMeasure>().WithMany().HasForeignKey(x => x.UnitId).OnDelete(DeleteBehavior.NoAction);
        b.ToTable(t => t.HasCheckConstraint("CK_ProductUnitConversions_Factor", "[FactorToBase] > 0"));
    }
}

internal sealed class ProductAttributeDefinitionConfig : IEntityTypeConfiguration<ProductAttributeDefinition>
{
    public void Configure(EntityTypeBuilder<ProductAttributeDefinition> b)
    {
        b.ToTable("ProductAttributeDefinitions", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.Code).HasMaxLength(50).IsUnicode(false);
        b.Property(x => x.OptionsJson).HasColumnName("Options").IsJson();
        b.HasIndex(x => new { x.TenantId, x.CategoryId, x.Code }).IsUnique().HasDatabaseName("UX_ProductAttributeDefinitions_TenantId_CategoryId_Code");
        b.HasOne<ProductCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.NoAction);
        b.HasEnumCheck<ProductAttributeDefinition, AttributeDataType>("ProductAttributeDefinitions", nameof(ProductAttributeDefinition.DataType));
        b.HasJsonCheck("ProductAttributeDefinitions", nameof(ProductAttributeDefinition.Name), "Options");
    }
}

internal sealed class ProductAttributeValueConfig : IEntityTypeConfiguration<ProductAttributeValue>
{
    public void Configure(EntityTypeBuilder<ProductAttributeValue> b)
    {
        b.ToTable("ProductAttributeValues", Schemas.Catalog);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ValueText).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.AttributeDefinitionId }).IsUnique().HasDatabaseName("UX_ProductAttributeValues_TenantId_ProductId_AttributeDefinitionId");
        b.HasIndex(x => new { x.TenantId, x.AttributeDefinitionId, x.ValueNumber }).HasDatabaseName("IX_ProductAttributeValues_TenantId_Def_ValueNumber");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.NoAction);
        b.HasOne<ProductAttributeDefinition>().WithMany().HasForeignKey(x => x.AttributeDefinitionId).OnDelete(DeleteBehavior.NoAction);
    }
}
