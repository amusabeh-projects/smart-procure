using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.UnitsOfMeasure;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.UnitOfMeasureDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.UnitsOfMeasure
{
    public class UnitOfMeasureService : IUnitOfMeasureService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;

        public UnitOfMeasureService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
        }

        #region Methods

        public async Task<Response<PagedResponseDTO<UnitOfMeasureDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.UnitOfMeasureRepository.GetAllWithPaginationAsync(
                    baseFilter.PageNumber,
                    baseFilter.PageSize,
                    orderBy: q => q.OrderByDescending(x => x.Id),
                    predicate: x => (!baseFilter.IsActive.HasValue || x.IsActive == baseFilter.IsActive) &&
                                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                                     x.Code.Contains(baseFilter.SearchText) ||
                                     x.Name.Contains(baseFilter.SearchText) ||
                                     (x.NameAr != null && x.NameAr.Contains(baseFilter.SearchText))),
                    includes: null);

            var itemsDto = items.PagedResult.Adapt<List<UnitOfMeasureDTO>>();

            return Response<PagedResponseDTO<UnitOfMeasureDTO>>.SuccessResponse(
                new PagedResponseDTO<UnitOfMeasureDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<UnitOfMeasureDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.UnitOfMeasureRepository.GetByIdAsync(id, null);

            if (entity == null)
                return NotFoundResponse();

            return Response<UnitOfMeasureDTO>.SuccessResponse(entity.Adapt<UnitOfMeasureDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<UnitOfMeasureDTO>> Create(UnitOfMeasureDTO dto)
        {
            if (await _unitOfWork.UnitOfMeasureRepository.AnyAsync(x => x.Code == dto.Code))
                return Response<UnitOfMeasureDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<UnitOfMeasure>();
            entity.Id = 0;
            await _unitOfWork.UnitOfMeasureRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<UnitOfMeasureDTO>.SuccessResponse(
                entity.Adapt<UnitOfMeasureDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<UnitOfMeasureDTO>> Update(UnitOfMeasureDTO dto)
        {
            var entity = await _unitOfWork.UnitOfMeasureRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.UnitOfMeasureRepository.AnyAsync(x => x.Code == dto.Code && x.Id != dto.Id))
                return Response<UnitOfMeasureDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.UnitOfMeasureRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<UnitOfMeasureDTO>.SuccessResponse(
                entity.Adapt<UnitOfMeasureDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.UnitOfMeasureRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.UnitOfMeasureRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<UnitOfMeasureDTO> NotFoundResponse()
        {
            return Response<UnitOfMeasureDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
