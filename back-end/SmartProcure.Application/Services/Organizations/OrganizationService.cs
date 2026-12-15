using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Organizations;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.OrganizationDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Enums;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Organizations
{
    /// <summary>The signed-in user's organization (Tenant). Tenants are not tenant-filtered, so every call uses the current TenantId.</summary>
    public class OrganizationService : IOrganizationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;

        public OrganizationService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService,
            ICurrentUserService currentUserService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
            _currentUserService = currentUserService;
        }

        #region Methods
        public async Task<Response<OrganizationDTO>> GetCurrent()
        {
            var tenant = await GetTenant();

            if (tenant == null)
                return NotFoundResponse();

            var dto = tenant.Adapt<OrganizationDTO>();
            dto.UsersCount = await CountUsers();
            dto.BranchesCount = await _unitOfWork.BranchRepository.GetCountAsync();
            dto.WarehousesCount = await _unitOfWork.WarehouseRepository.GetCountAsync();

            return Response<OrganizationDTO>.SuccessResponse(dto, _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<OrganizationDTO>> Update(OrganizationDTO dto)
        {
            var tenant = await GetTenant();

            if (tenant == null)
                return NotFoundResponse();

            if (string.IsNullOrWhiteSpace(dto.Name))
                return Response<OrganizationDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.RequiredFields));

            // Slug, status, plan and trial dates are platform-owned and never change here.
            tenant.Name = dto.Name.Trim();
            tenant.NameAr = dto.NameAr;
            tenant.LegalName = dto.LegalName;
            tenant.TaxNumber = dto.TaxNumber;
            tenant.Email = dto.Email;
            tenant.Phone = dto.Phone;
            tenant.Address = dto.Address;
            tenant.CountryId = dto.CountryId;
            tenant.CurrencyId = dto.CurrencyId;
            tenant.IndustryId = dto.IndustryId;
            tenant.TimeZone = dto.TimeZone;
            tenant.DefaultLanguage = dto.DefaultLanguage == "ar" ? "ar" : "en";

            _unitOfWork.TenantRepository.Update(tenant);
            await _unitOfWork.SaveChangesAsync();

            return await GetCurrentWithMessage(TranslationKeysEnum.UpdatedSuccessfully);
        }

        public async Task<Response<bool>> CompleteSetup()
        {
            var tenant = await _unitOfWork.TenantRepository.GetByIdAsync(_currentUserService.TenantId);

            if (tenant == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            tenant.IsSetupCompleted = true;
            _unitOfWork.TenantRepository.Update(tenant);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<bool> IsWithinPlanLimit(PlanLimitType limitType)
        {
            var tenant = await GetTenant();
            var plan = tenant?.SubscriptionPlan;

            if (plan == null)
                return true;

            return limitType switch
            {
                PlanLimitType.Users => await CountUsers() < plan.MaxUsers,
                PlanLimitType.Branches => await _unitOfWork.BranchRepository.GetCountAsync() < plan.MaxBranches,
                PlanLimitType.Warehouses => await _unitOfWork.WarehouseRepository.GetCountAsync() < plan.MaxWarehouses,
                _ => true
            };
        }
        #endregion

        #region Helpers
        private Task<Tenant> GetTenant()
            => _unitOfWork.TenantRepository.GetByIdAsync(_currentUserService.TenantId, includes: x => x
                .Include(x => x.Country)
                .Include(x => x.Currency)
                .Include(x => x.Industry)
                .Include(x => x.Status)
                .Include(x => x.SubscriptionPlan));

        private Task<int> CountUsers()
            => _unitOfWork.UserRepository.GetCountAsync(x => x.StatusId == (int)UserStatusEnum.Active);

        private async Task<Response<OrganizationDTO>> GetCurrentWithMessage(string key)
        {
            var response = await GetCurrent();
            response.Message = _localizationService.GetLocalizedValue(key);
            return response;
        }

        private Response<OrganizationDTO> NotFoundResponse()
        {
            return Response<OrganizationDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
