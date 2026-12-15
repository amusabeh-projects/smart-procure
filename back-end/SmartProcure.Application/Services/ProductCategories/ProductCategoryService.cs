using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.ProductCategories;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.ProductCategoryDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.ProductCategories
{
    public class ProductCategoryService : IProductCategoryService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;

        public ProductCategoryService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
        }

        #region Methods

        public async Task<Response<PagedResponseDTO<ProductCategoryDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.ProductCategoryRepository.GetAllWithPaginationAsync(
                    baseFilter.PageNumber,
                    baseFilter.PageSize,
                    orderBy: q => q.OrderByDescending(x => x.Id),
                    predicate: x => (!baseFilter.IsActive.HasValue || x.IsActive == baseFilter.IsActive) &&
                                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                                     x.Code.Contains(baseFilter.SearchText) ||
                                     x.Name.Contains(baseFilter.SearchText) ||
                                     (x.NameAr != null && x.NameAr.Contains(baseFilter.SearchText))),
                    includes: x => x
                                    .Include(x => x.Parent));

            var itemsDto = items.PagedResult.Adapt<List<ProductCategoryDTO>>();

            return Response<PagedResponseDTO<ProductCategoryDTO>>.SuccessResponse(
                new PagedResponseDTO<ProductCategoryDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<ProductCategoryDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.ProductCategoryRepository.GetByIdAsync(id, x => x
                                    .Include(x => x.Parent));

            if (entity == null)
                return NotFoundResponse();

            return Response<ProductCategoryDTO>.SuccessResponse(entity.Adapt<ProductCategoryDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<ProductCategoryDTO>> Create(ProductCategoryDTO dto)
        {
            if (await _unitOfWork.ProductCategoryRepository.AnyAsync(x => x.Code == dto.Code))
                return Response<ProductCategoryDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<ProductCategory>();
            entity.Id = 0;
            await _unitOfWork.ProductCategoryRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<ProductCategoryDTO>.SuccessResponse(
                entity.Adapt<ProductCategoryDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<ProductCategoryDTO>> Update(ProductCategoryDTO dto)
        {
            var entity = await _unitOfWork.ProductCategoryRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.ProductCategoryRepository.AnyAsync(x => x.Code == dto.Code && x.Id != dto.Id))
                return Response<ProductCategoryDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.ProductCategoryRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<ProductCategoryDTO>.SuccessResponse(
                entity.Adapt<ProductCategoryDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.ProductCategoryRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.ProductCategoryRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<ProductCategoryDTO> NotFoundResponse()
        {
            return Response<ProductCategoryDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
