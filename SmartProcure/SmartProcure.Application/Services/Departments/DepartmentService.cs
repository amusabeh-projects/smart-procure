using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Departments;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.DepartmentDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Departments
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;

        public DepartmentService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
        }

        #region Methods

        public async Task<Response<PagedResponseDTO<DepartmentDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.DepartmentRepository.GetAllWithPaginationAsync(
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

            var itemsDto = items.PagedResult.Adapt<List<DepartmentDTO>>();

            return Response<PagedResponseDTO<DepartmentDTO>>.SuccessResponse(
                new PagedResponseDTO<DepartmentDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<DepartmentDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.DepartmentRepository.GetByIdAsync(id, x => x
                                    .Include(x => x.Branch));

            if (entity == null)
                return NotFoundResponse();

            return Response<DepartmentDTO>.SuccessResponse(entity.Adapt<DepartmentDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<DepartmentDTO>> Create(DepartmentDTO dto)
        {
            if (await _unitOfWork.DepartmentRepository.AnyAsync(x => x.Code == dto.Code))
                return Response<DepartmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<Department>();
            entity.Id = 0;
            await _unitOfWork.DepartmentRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<DepartmentDTO>.SuccessResponse(
                entity.Adapt<DepartmentDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<DepartmentDTO>> Update(DepartmentDTO dto)
        {
            var entity = await _unitOfWork.DepartmentRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.DepartmentRepository.AnyAsync(x => x.Code == dto.Code && x.Id != dto.Id))
                return Response<DepartmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.DepartmentRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<DepartmentDTO>.SuccessResponse(
                entity.Adapt<DepartmentDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.DepartmentRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.DepartmentRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<DepartmentDTO> NotFoundResponse()
        {
            return Response<DepartmentDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
