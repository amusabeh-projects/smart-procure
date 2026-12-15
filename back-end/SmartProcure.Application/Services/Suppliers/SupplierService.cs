using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Suppliers;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.SupplierDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Suppliers
{
    public class SupplierService : ISupplierService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;

        public SupplierService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
        }

        #region Methods

        public async Task<Response<PagedResponseDTO<SupplierDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.SupplierRepository.GetAllWithPaginationAsync(
                    baseFilter.PageNumber,
                    baseFilter.PageSize,
                    orderBy: q => q.OrderByDescending(x => x.Id),
                    predicate: x => (!baseFilter.StatusId.HasValue || x.StatusId == baseFilter.StatusId) &&
                                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                                     x.Code.Contains(baseFilter.SearchText) ||
                                     x.Name.Contains(baseFilter.SearchText) ||
                                     (x.NameAr != null && x.NameAr.Contains(baseFilter.SearchText)) ||
                                     (x.Email != null && x.Email.Contains(baseFilter.SearchText)) ||
                                     (x.TaxNumber != null && x.TaxNumber.Contains(baseFilter.SearchText))),
                    includes: x => x
                                    .Include(x => x.Country)
                                    .Include(x => x.PaymentTerm)
                                    .Include(x => x.Status));

            var itemsDto = items.PagedResult.Adapt<List<SupplierDTO>>();

            return Response<PagedResponseDTO<SupplierDTO>>.SuccessResponse(
                new PagedResponseDTO<SupplierDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<SupplierDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.SupplierRepository.GetByIdAsync(id, x => x
                                    .Include(x => x.Country)
                                    .Include(x => x.PaymentTerm)
                                    .Include(x => x.Status));

            if (entity == null)
                return NotFoundResponse();

            return Response<SupplierDTO>.SuccessResponse(entity.Adapt<SupplierDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<SupplierDTO>> Create(SupplierDTO dto)
        {
            if (await _unitOfWork.SupplierRepository.AnyAsync(x => x.Code == dto.Code))
                return Response<SupplierDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            var entity = dto.Adapt<Supplier>();
            entity.Id = 0;
            await _unitOfWork.SupplierRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<SupplierDTO>.SuccessResponse(
                entity.Adapt<SupplierDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<SupplierDTO>> Update(SupplierDTO dto)
        {
            var entity = await _unitOfWork.SupplierRepository.GetByIdAsync(dto.Id);

            if (entity == null)
                return NotFoundResponse();

            if (await _unitOfWork.SupplierRepository.AnyAsync(x => x.Code == dto.Code && x.Id != dto.Id))
                return Response<SupplierDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CodeAlreadyExists));

            dto.Adapt(entity);
            _unitOfWork.SupplierRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<SupplierDTO>.SuccessResponse(
                entity.Adapt<SupplierDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.SupplierRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            entity.IsDeleted = true;
            _unitOfWork.SupplierRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }
        #endregion

        #region Helpers
        private Response<SupplierDTO> NotFoundResponse()
        {
            return Response<SupplierDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
