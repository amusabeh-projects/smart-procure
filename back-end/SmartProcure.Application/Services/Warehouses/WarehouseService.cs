using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Warehouses;
using SmartProcure.Application.Interfaces.Organizations;
using SmartProcure.Domain.Enums;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.WarehouseDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Warehouses
{
    public class WarehouseService : IWarehouseService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly IOrganizationService _organizationService;

        public WarehouseService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService,
            IOrganizationService organizationService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
            _organizationService = organizationService;
        }

        #region Methods

        public async Task<Response<PagedResponseDTO<WarehouseDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.WarehouseRepository.GetAllWithPaginationAsync(
                    baseFilter.PageNumber,
                    baseFilter.PageSize,
                    orderBy: q => q.OrderByDescending(x => x.Id),
                    predicate: x => (!baseFilter.BranchId.HasValue || x.BranchId == baseFilter.BranchId) &&
                                    (!baseFilter.IsActive.HasValue || x.IsActive == baseFilter.IsActive) &&
                                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                                     x.Code.Contains(baseFilter.SearchText) ||
                                     x.Name.Contains(baseFilter.SearchText) ||
                                     (x.NameAr != null && x.NameAr.Contains(baseFilter.SearchText))),
                    includes: x => x
                                    .Include(x => x.Branch));

            var itemsDto = items.PagedResult.Adapt<List<WarehouseDTO>>();

            return Response<PagedResponseDTO<WarehouseDTO>>.SuccessResponse(
                new PagedResponseDTO<WarehouseDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<WarehouseDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.WarehouseRepository.GetByIdAsync(id, x => x
                                    .Include(x => x.Branch));

            if (entity == null)
                return NotFoundResponse();

            return Response<WarehouseDTO>.SuccessResponse(entity.Adapt<WarehouseDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<WarehouseDTO>> Create(WarehouseDTO dto)
        {
            if (!await _organizationService.IsWithinPlanLimit(PlanLimitType.Warehouses))
                return Response<WarehouseDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.PlanLimitReached));

            if (await _unitOfWork.WarehouseRepository.AnyAsync(x => x.Code == dto.Code))
                return Response<WarehouseDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<Warehouse>();
            entity.Id = 0;
            await _unitOfWork.WarehouseRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<WarehouseDTO>.SuccessResponse(
                entity.Adapt<WarehouseDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<WarehouseDTO>> Update(WarehouseDTO dto)
        {
            var entity = await _unitOfWork.WarehouseRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.WarehouseRepository.AnyAsync(x => x.Code == dto.Code && x.Id != dto.Id))
                return Response<WarehouseDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.WarehouseRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<WarehouseDTO>.SuccessResponse(
                entity.Adapt<WarehouseDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.WarehouseRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.WarehouseRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<WarehouseDTO> NotFoundResponse()
        {
            return Response<WarehouseDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
