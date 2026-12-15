using SmartProcure.Domain.DTOs.AttachmentDTOs;
using SmartProcure.Domain.DTOs.GoodsReceiptDTOs;
using SmartProcure.Domain.DTOs.OrganizationDTOs;
using SmartProcure.Domain.DTOs.PurchaseOrderDTOs;
using SmartProcure.Domain.DTOs.PurchaseRequestDTOs;
using SmartProcure.Domain.DTOs.StockAdjustmentDTOs;
using SmartProcure.Domain.DTOs.StockDTOs;
using SmartProcure.Domain.DTOs.UserDTOs;
using SmartProcure.Domain.DTOs.BranchDTOs;
using SmartProcure.Domain.DTOs.WarehouseDTOs;
using SmartProcure.Domain.DTOs.DepartmentDTOs;
using SmartProcure.Domain.DTOs.ProductCategoryDTOs;
using SmartProcure.Domain.DTOs.UnitOfMeasureDTOs;
using SmartProcure.Domain.DTOs.ProductDTOs;
using SmartProcure.Domain.DTOs.SupplierDTOs;
using SmartProcure.Domain.Entities;
using Mapster;

namespace SmartProcure.Application.Mapping
{
    public static class SystemMappingProfile
    {
        public static void RegisterMappings(TypeAdapterConfig config)
        {
            #region Users & Organization
            config.NewConfig<User, UserDTO>()
                .Ignore(dest => dest.Password)
                .Map(dest => dest.RoleName, src => src.Role.Name)
                .Map(dest => dest.StatusName, src => src.Status.Name)
                .Map(dest => dest.BranchName, src => src.Branch.Name)
                .Map(dest => dest.DepartmentName, src => src.Department.Name);

            config.NewConfig<UserDTO, User>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.Password)
                .Ignore(dest => dest.MfaEnabled)
                .Ignore(dest => dest.LastLoginAt)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<User, ProfileDTO>()
                .Map(dest => dest.RoleName, src => src.Role.Name)
                .Map(dest => dest.OrganizationName, src => src.Tenant.Name);

            config.NewConfig<Tenant, OrganizationDTO>()
                .Map(dest => dest.CountryName, src => src.Country.Name)
                .Map(dest => dest.CurrencyName, src => src.Currency.Name)
                .Map(dest => dest.CurrencyCode, src => src.Currency.Code)
                .Map(dest => dest.IndustryName, src => src.Industry.Name)
                .Map(dest => dest.StatusName, src => src.Status.Name)
                .Map(dest => dest.SubscriptionPlanName, src => src.SubscriptionPlan.Name)
                .Map(dest => dest.MaxUsers, src => src.SubscriptionPlan.MaxUsers)
                .Map(dest => dest.MaxBranches, src => src.SubscriptionPlan.MaxBranches)
                .Map(dest => dest.MaxWarehouses, src => src.SubscriptionPlan.MaxWarehouses);
            #endregion

            #region Master data
            config.NewConfig<Branch, BranchDTO>();

            config.NewConfig<BranchDTO, Branch>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<Warehouse, WarehouseDTO>()
                .Map(dest => dest.BranchName, src => src.Branch.Name);

            config.NewConfig<WarehouseDTO, Warehouse>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<Department, DepartmentDTO>()
                .Map(dest => dest.BranchName, src => src.Branch.Name);

            config.NewConfig<DepartmentDTO, Department>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<ProductCategory, ProductCategoryDTO>()
                .Map(dest => dest.ParentName, src => src.Parent.Name);

            config.NewConfig<ProductCategoryDTO, ProductCategory>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<UnitOfMeasure, UnitOfMeasureDTO>();

            config.NewConfig<UnitOfMeasureDTO, UnitOfMeasure>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<Product, ProductDTO>()
                .Map(dest => dest.CategoryName, src => src.Category.Name)
                .Map(dest => dest.UnitOfMeasureName, src => src.UnitOfMeasure.Name);

            config.NewConfig<ProductDTO, Product>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);

            config.NewConfig<Supplier, SupplierDTO>()
                .Map(dest => dest.CountryName, src => src.Country.Name)
                .Map(dest => dest.PaymentTermName, src => src.PaymentTerm.Name)
                .Map(dest => dest.StatusName, src => src.Status.Name);

            config.NewConfig<SupplierDTO, Supplier>()
                .Ignore(dest => dest.Id)
                .Ignore(dest => dest.CreatedAt)
                .Ignore(dest => dest.UpdatedAt);
            #endregion

            #region Purchase requests
            config.NewConfig<PurchaseRequestLine, PurchaseRequestLineDTO>()
                .Map(dest => dest.ProductName, src => src.Product.Name)
                .Map(dest => dest.ProductSku, src => src.Product.Sku);

            config.NewConfig<PurchaseRequestAttachment, PurchaseRequestAttachmentDTO>();

            config.NewConfig<PurchaseRequest, PurchaseRequestDTO>()
                .Ignore(dest => dest.Files)
                .Ignore(dest => dest.LinesJson)
                .Map(dest => dest.RequesterName, src => src.Requester.FullName)
                .Map(dest => dest.ApprovedByName, src => src.ApprovedBy.FullName)
                .Map(dest => dest.BranchName, src => src.Branch.Name)
                .Map(dest => dest.DepartmentName, src => src.Department.Name)
                .Map(dest => dest.PriorityName, src => src.Priority.Name)
                .Map(dest => dest.StatusName, src => src.Status.Name)
                .Map(dest => dest.EstimatedTotal, src => src.Lines.Sum(l => l.Quantity * l.EstimatedUnitPrice))
                .Map(dest => dest.SavedAttachments, src => src.Attachments);
            #endregion

            #region Purchase orders & receipts
            config.NewConfig<PurchaseOrderLine, PurchaseOrderLineDTO>()
                .Map(dest => dest.ProductName, src => src.Product.Name)
                .Map(dest => dest.ProductSku, src => src.Product.Sku)
                .Map(dest => dest.LineTotal, src => src.Quantity * src.UnitPrice);

            config.NewConfig<PurchaseOrder, PurchaseOrderDTO>()
                .Map(dest => dest.SupplierName, src => src.Supplier.Name)
                .Map(dest => dest.PurchaseRequestNumber, src => src.PurchaseRequest.Number)
                .Map(dest => dest.BranchName, src => src.Branch.Name)
                .Map(dest => dest.WarehouseName, src => src.Warehouse.Name)
                .Map(dest => dest.StatusName, src => src.Status.Name)
                .Map(dest => dest.CurrencyCode, src => src.Currency.Code)
                .Map(dest => dest.CreatedByName, src => src.CreatedBy.FullName);

            config.NewConfig<GoodsReceiptLine, GoodsReceiptLineDTO>()
                .Map(dest => dest.ProductName, src => src.Product.Name)
                .Map(dest => dest.ProductSku, src => src.Product.Sku);

            config.NewConfig<GoodsReceipt, GoodsReceiptDTO>()
                .Map(dest => dest.PurchaseOrderNumber, src => src.PurchaseOrder.Number)
                .Map(dest => dest.SupplierName, src => src.PurchaseOrder.Supplier.Name)
                .Map(dest => dest.WarehouseName, src => src.Warehouse.Name)
                .Map(dest => dest.ReceivedByName, src => src.ReceivedBy.FullName);
            #endregion

            #region Stock
            config.NewConfig<StockBalance, StockBalanceDTO>()
                .Map(dest => dest.WarehouseName, src => src.Warehouse.Name)
                .Map(dest => dest.ProductName, src => src.Product.Name)
                .Map(dest => dest.ProductSku, src => src.Product.Sku)
                .Map(dest => dest.UnitOfMeasureName, src => src.Product.UnitOfMeasure.Name)
                .Map(dest => dest.MinimumStock, src => src.Product.MinimumStock)
                .Map(dest => dest.IsLowStock, src => src.Product.MinimumStock > 0 && src.Quantity <= src.Product.MinimumStock);

            config.NewConfig<StockTransaction, StockTransactionDTO>()
                .Map(dest => dest.WarehouseName, src => src.Warehouse.Name)
                .Map(dest => dest.ProductName, src => src.Product.Name)
                .Map(dest => dest.ProductSku, src => src.Product.Sku)
                .Map(dest => dest.TransactionTypeName, src => src.TransactionType.Name)
                .Map(dest => dest.UserName, src => src.User.FullName);

            config.NewConfig<StockAdjustmentLine, StockAdjustmentLineDTO>()
                .Map(dest => dest.ProductName, src => src.Product.Name)
                .Map(dest => dest.ProductSku, src => src.Product.Sku);

            config.NewConfig<StockAdjustment, StockAdjustmentDTO>()
                .Map(dest => dest.WarehouseName, src => src.Warehouse.Name)
                .Map(dest => dest.ReasonName, src => src.Reason.Name)
                .Map(dest => dest.AdjustedByName, src => src.AdjustedBy.FullName);
            #endregion
        }
    }
}
