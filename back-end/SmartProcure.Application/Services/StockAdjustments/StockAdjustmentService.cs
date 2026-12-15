using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Stock;
using SmartProcure.Application.Interfaces.StockAdjustments;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.StockAdjustmentDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.StockAdjustments
{
    public class StockAdjustmentService : IStockAdjustmentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IStockService _stockService;

        public StockAdjustmentService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService,
            ICurrentUserService currentUserService,
            IStockService stockService
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
            _currentUserService = currentUserService;
            _stockService = stockService;
        }

        #region Methods
        public async Task<Response<PagedResponseDTO<StockAdjustmentDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.StockAdjustmentRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (!baseFilter.WarehouseId.HasValue || x.WarehouseId == baseFilter.WarehouseId) &&
                    (!baseFilter.StatusId.HasValue || x.ReasonId == baseFilter.StatusId) &&
                    (!baseFilter.FromDate.HasValue || x.AdjustedAt >= baseFilter.FromDate) &&
                    (!baseFilter.ToDate.HasValue || x.AdjustedAt < baseFilter.ToDate.Value.AddDays(1)) &&
                    (string.IsNullOrEmpty(baseFilter.SearchText) || x.Number.Contains(baseFilter.SearchText)),
                orderBy: q => q.OrderByDescending(x => x.Id),
                includes: x => x
                    .Include(x => x.Warehouse)
                    .Include(x => x.Reason)
                    .Include(x => x.AdjustedBy));

            var itemsDto = items.PagedResult.Adapt<List<StockAdjustmentDTO>>();

            return Response<PagedResponseDTO<StockAdjustmentDTO>>.SuccessResponse(
                new PagedResponseDTO<StockAdjustmentDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<StockAdjustmentDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.StockAdjustmentRepository.GetByIdAsync(id, x => x
                .Include(x => x.Warehouse)
                .Include(x => x.Reason)
                .Include(x => x.AdjustedBy)
                .Include(x => x.Lines)
                    .ThenInclude(x => x.Product));

            if (entity == null)
                return NotFoundResponse();

            return Response<StockAdjustmentDTO>.SuccessResponse(entity.Adapt<StockAdjustmentDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<StockAdjustmentDTO>> Create(StockAdjustmentDTO dto)
        {
            var lines = dto.Lines.Where(l => l.QuantityChange != 0).ToList();
            if (lines.Count == 0)
                return Response<StockAdjustmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NoLines));

            if (!await _unitOfWork.WarehouseRepository.AnyAsync(x => x.Id == dto.WarehouseId)
                || !await _unitOfWork.AdjustmentReasonRepository.AnyAsync(x => x.Id == dto.ReasonId))
                return Response<StockAdjustmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.RequiredFields));

            var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
            if (await _unitOfWork.ProductRepository.GetCountAsync(x => productIds.Contains(x.Id)) != productIds.Count)
                return NotFoundResponse();

            using var transaction = _unitOfWork.BeginTransaction();
            try
            {
                var last = await _unitOfWork.StockAdjustmentRepository.GetFirstOrDefaultAsync(x => true, orderBy: q => q.OrderByDescending(x => x.Id));

                var entity = new StockAdjustment
                {
                    Number = DocumentNumber.Next(DocumentNumber.StockAdjustment, last?.Number),
                    WarehouseId = dto.WarehouseId,
                    ReasonId = dto.ReasonId,
                    AdjustedById = _currentUserService.UserId,
                    AdjustedAt = DateTime.UtcNow,
                    Notes = dto.Notes
                };

                foreach (var line in lines)
                {
                    entity.Lines.Add(new StockAdjustmentLine { ProductId = line.ProductId, QuantityChange = line.QuantityChange });

                    var type = line.QuantityChange > 0 ? TransactionTypeEnum.AdjustmentIn : TransactionTypeEnum.AdjustmentOut;
                    if (!await _stockService.Post(dto.WarehouseId, line.ProductId, line.QuantityChange, (int)type, entity.Number, dto.Notes))
                    {
                        await transaction.RollbackAsync();
                        return Response<StockAdjustmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InsufficientStock));
                    }
                }

                await _unitOfWork.StockAdjustmentRepository.AddAsync(entity);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdWithMessage(entity.Id, TranslationKeysEnum.AddedSuccessfully);
            }
            catch
            {
                await transaction.RollbackAsync();
                return Response<StockAdjustmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InputError));
            }
        }
        #endregion

        #region Helpers
        private async Task<Response<StockAdjustmentDTO>> GetByIdWithMessage(int id, string key)
        {
            var response = await GetById(id);
            response.Message = _localizationService.GetLocalizedValue(key);
            return response;
        }

        private Response<StockAdjustmentDTO> NotFoundResponse()
            => Response<StockAdjustmentDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        #endregion
    }
}
