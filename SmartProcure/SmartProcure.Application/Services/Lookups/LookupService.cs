using SmartProcure.Application.Interfaces;
using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.LookupDTOs;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;

namespace SmartProcure.Application.Services
{
    public class LookupService : ILookupService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;

        public LookupService(IUnitOfWork unitOfWork, ILocalizationService localizationService)
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
        }

        public async Task<Response<List<LookupDTO>>> GetDropdownValuesAsync(int lookupType)
        {
            switch (lookupType)
            {
                case (int)LookupType.Roles:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetRolesDropdownAsync());

                case (int)LookupType.UserStatuses:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetUserStatusesDropdownAsync());

                case (int)LookupType.TenantStatuses:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetTenantStatusesDropdownAsync());

                case (int)LookupType.Industries:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetIndustriesDropdownAsync());

                case (int)LookupType.Currencies:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetCurrenciesDropdownAsync());

                case (int)LookupType.Countries:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetCountriesDropdownAsync());

                case (int)LookupType.SubscriptionPlans:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetSubscriptionPlansDropdownAsync());

                case (int)LookupType.RequestStatuses:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetRequestStatusesDropdownAsync());

                case (int)LookupType.RequestPriorities:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetRequestPrioritiesDropdownAsync());

                case (int)LookupType.PurchaseOrderStatuses:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetPurchaseOrderStatusesDropdownAsync());

                case (int)LookupType.PaymentTerms:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetPaymentTermsDropdownAsync());

                case (int)LookupType.SupplierStatuses:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetSupplierStatusesDropdownAsync());

                case (int)LookupType.TransactionTypes:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetTransactionTypesDropdownAsync());

                case (int)LookupType.AdjustmentReasons:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetAdjustmentReasonsDropdownAsync());

                case (int)LookupType.Branches:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetBranchesDropdownAsync());

                case (int)LookupType.Warehouses:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetWarehousesDropdownAsync());

                case (int)LookupType.Departments:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetDepartmentsDropdownAsync());

                case (int)LookupType.ProductCategories:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetProductCategoriesDropdownAsync());

                case (int)LookupType.UnitsOfMeasure:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetUnitsOfMeasureDropdownAsync());

                case (int)LookupType.Products:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetProductsDropdownAsync());

                case (int)LookupType.Suppliers:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetSuppliersDropdownAsync());

                case (int)LookupType.Users:
                    return Response<List<LookupDTO>>.SuccessResponse(await GetUsersDropdownAsync());

                default:
                    return Response<List<LookupDTO>>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
            }
        }

        #region Roles
        private async Task<List<LookupDTO>> GetRolesDropdownAsync()
        {
            var data = await _unitOfWork.RoleRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region UserStatuses
        private async Task<List<LookupDTO>> GetUserStatusesDropdownAsync()
        {
            var data = await _unitOfWork.UserStatusRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region TenantStatuses
        private async Task<List<LookupDTO>> GetTenantStatusesDropdownAsync()
        {
            var data = await _unitOfWork.TenantStatusRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Industries
        private async Task<List<LookupDTO>> GetIndustriesDropdownAsync()
        {
            var data = await _unitOfWork.IndustryRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Currencies
        private async Task<List<LookupDTO>> GetCurrenciesDropdownAsync()
        {
            var data = await _unitOfWork.CurrencyRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = $"{x.Code} - {Localize(x.Name, x.NameAr)}"
            }).ToList();
        }
        #endregion

        #region Countries
        private async Task<List<LookupDTO>> GetCountriesDropdownAsync()
        {
            var data = await _unitOfWork.CountryRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region SubscriptionPlans
        private async Task<List<LookupDTO>> GetSubscriptionPlansDropdownAsync()
        {
            var data = await _unitOfWork.SubscriptionPlanRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region RequestStatuses
        private async Task<List<LookupDTO>> GetRequestStatusesDropdownAsync()
        {
            var data = await _unitOfWork.RequestStatusRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region RequestPriorities
        private async Task<List<LookupDTO>> GetRequestPrioritiesDropdownAsync()
        {
            var data = await _unitOfWork.RequestPriorityRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region PurchaseOrderStatuses
        private async Task<List<LookupDTO>> GetPurchaseOrderStatusesDropdownAsync()
        {
            var data = await _unitOfWork.PurchaseOrderStatusRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region PaymentTerms
        private async Task<List<LookupDTO>> GetPaymentTermsDropdownAsync()
        {
            var data = await _unitOfWork.PaymentTermRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region SupplierStatuses
        private async Task<List<LookupDTO>> GetSupplierStatusesDropdownAsync()
        {
            var data = await _unitOfWork.SupplierStatusRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region TransactionTypes
        private async Task<List<LookupDTO>> GetTransactionTypesDropdownAsync()
        {
            var data = await _unitOfWork.TransactionTypeRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region AdjustmentReasons
        private async Task<List<LookupDTO>> GetAdjustmentReasonsDropdownAsync()
        {
            var data = await _unitOfWork.AdjustmentReasonRepository.GetAllAsync();
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Branches
        private async Task<List<LookupDTO>> GetBranchesDropdownAsync()
        {
            var data = await _unitOfWork.BranchRepository.GetAllAsync(x => x.IsActive, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Warehouses
        private async Task<List<LookupDTO>> GetWarehousesDropdownAsync()
        {
            var data = await _unitOfWork.WarehouseRepository.GetAllAsync(x => x.IsActive, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Departments
        private async Task<List<LookupDTO>> GetDepartmentsDropdownAsync()
        {
            var data = await _unitOfWork.DepartmentRepository.GetAllAsync(x => x.IsActive, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region ProductCategories
        private async Task<List<LookupDTO>> GetProductCategoriesDropdownAsync()
        {
            var data = await _unitOfWork.ProductCategoryRepository.GetAllAsync(x => x.IsActive, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region UnitsOfMeasure
        private async Task<List<LookupDTO>> GetUnitsOfMeasureDropdownAsync()
        {
            var data = await _unitOfWork.UnitOfMeasureRepository.GetAllAsync(x => x.IsActive, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Products
        private async Task<List<LookupDTO>> GetProductsDropdownAsync()
        {
            var data = await _unitOfWork.ProductRepository.GetAllAsync(x => x.IsActive, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = $"{x.Sku} - {Localize(x.Name, x.NameAr)}"
            }).ToList();
        }
        #endregion

        #region Suppliers
        private async Task<List<LookupDTO>> GetSuppliersDropdownAsync()
        {
            var data = await _unitOfWork.SupplierRepository.GetAllAsync(x => x.StatusId == (int)SupplierStatusEnum.Active, q => q.OrderBy(x => x.Name));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = Localize(x.Name, x.NameAr)
            }).ToList();
        }
        #endregion

        #region Users
        private async Task<List<LookupDTO>> GetUsersDropdownAsync()
        {
            var data = await _unitOfWork.UserRepository.GetAllAsync(x => x.StatusId == (int)UserStatusEnum.Active, q => q.OrderBy(x => x.FullName));
            return data.Select(x => new LookupDTO
            {
                Id = x.Id,
                Value = x.FullName
            }).ToList();
        }
        #endregion

        #region Helpers
        private string Localize(string name, string? nameAr)
            => _localizationService.IsArabic && !string.IsNullOrWhiteSpace(nameAr) ? nameAr : name;
        #endregion
    }
}
