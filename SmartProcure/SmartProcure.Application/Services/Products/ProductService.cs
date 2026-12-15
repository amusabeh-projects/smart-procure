using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Products;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.ProductDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Products
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;

        public ProductService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
        }

        #region Methods

        public async Task<Response<PagedResponseDTO<ProductDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.ProductRepository.GetAllWithPaginationAsync(
                    baseFilter.PageNumber,
                    baseFilter.PageSize,
                    orderBy: q => q.OrderByDescending(x => x.Id),
                    predicate: x => (!baseFilter.CategoryId.HasValue || x.CategoryId == baseFilter.CategoryId) &&
                                    (!baseFilter.IsActive.HasValue || x.IsActive == baseFilter.IsActive) &&
                                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                                     x.Sku.Contains(baseFilter.SearchText) ||
                                     x.Name.Contains(baseFilter.SearchText) ||
                                     (x.NameAr != null && x.NameAr.Contains(baseFilter.SearchText)) ||
                                     (x.Barcode != null && x.Barcode.Contains(baseFilter.SearchText))),
                    includes: x => x
                                    .Include(x => x.Category)
                                    .Include(x => x.UnitOfMeasure));

            var itemsDto = items.PagedResult.Adapt<List<ProductDTO>>();

            return Response<PagedResponseDTO<ProductDTO>>.SuccessResponse(
                new PagedResponseDTO<ProductDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<ProductDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.ProductRepository.GetByIdAsync(id, x => x
                                    .Include(x => x.Category)
                                    .Include(x => x.UnitOfMeasure));

            if (entity == null)
                return NotFoundResponse();

            return Response<ProductDTO>.SuccessResponse(entity.Adapt<ProductDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<ProductDTO>> Create(ProductDTO dto)
        {
            if (await _unitOfWork.ProductRepository.AnyAsync(x => x.Sku == dto.Sku))
                return Response<ProductDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<Product>();
            entity.Id = 0;
            await _unitOfWork.ProductRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<ProductDTO>.SuccessResponse(
                entity.Adapt<ProductDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<ProductDTO>> Update(ProductDTO dto)
        {
            var entity = await _unitOfWork.ProductRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.ProductRepository.AnyAsync(x => x.Sku == dto.Sku && x.Id != dto.Id))
                return Response<ProductDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.ProductRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<ProductDTO>.SuccessResponse(
                entity.Adapt<ProductDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.ProductRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.ProductRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<ProductDTO> NotFoundResponse()
        {
            return Response<ProductDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
