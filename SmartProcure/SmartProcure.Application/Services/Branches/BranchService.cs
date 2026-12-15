using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Branches;
using SmartProcure.Application.Interfaces.Organizations;
using SmartProcure.Domain.Enums;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.BranchDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Branches
{
    public class BranchService : IBranchService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly IOrganizationService _organizationService;

        public BranchService(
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

        public async Task<Response<PagedResponseDTO<BranchDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.BranchRepository.GetAllWithPaginationAsync(
                    baseFilter.PageNumber,
                    baseFilter.PageSize,
                    orderBy: q => q.OrderByDescending(x => x.Id),
                    predicate: x => (!baseFilter.IsActive.HasValue || x.IsActive == baseFilter.IsActive) &&
                                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                                     x.Code.Contains(baseFilter.SearchText) ||
                                     x.Name.Contains(baseFilter.SearchText) ||
                                     (x.NameAr != null && x.NameAr.Contains(baseFilter.SearchText))),
                    includes: null);

            var itemsDto = items.PagedResult.Adapt<List<BranchDTO>>();

            return Response<PagedResponseDTO<BranchDTO>>.SuccessResponse(
                new PagedResponseDTO<BranchDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<BranchDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.BranchRepository.GetByIdAsync(id, null);

            if (entity == null)
                return NotFoundResponse();

            return Response<BranchDTO>.SuccessResponse(entity.Adapt<BranchDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<BranchDTO>> Create(BranchDTO dto)
        {
            if (!await _organizationService.IsWithinPlanLimit(PlanLimitType.Branches))
                return Response<BranchDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.PlanLimitReached));

            if (await _unitOfWork.BranchRepository.AnyAsync(x => x.Code == dto.Code))
                return Response<BranchDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<Branch>();
            entity.Id = 0;
            await _unitOfWork.BranchRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<BranchDTO>.SuccessResponse(
                entity.Adapt<BranchDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<BranchDTO>> Update(BranchDTO dto)
        {
            var entity = await _unitOfWork.BranchRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.BranchRepository.AnyAsync(x => x.Code == dto.Code && x.Id != dto.Id))
                return Response<BranchDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.BranchRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<BranchDTO>.SuccessResponse(
                entity.Adapt<BranchDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.BranchRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.BranchRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<BranchDTO> NotFoundResponse()
        {
            return Response<BranchDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
