using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.GoodsReceipts;
using SmartProcure.Application.Interfaces.Stock;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.GoodsReceiptDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.GoodsReceipts
{
    /// <summary>Receiving against an issued purchase order: adds stock, updates received quantities and the order status.</summary>
    public class GoodsReceiptService : IGoodsReceiptService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IStockService _stockService;

        public GoodsReceiptService(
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
        public async Task<Response<PagedResponseDTO<GoodsReceiptDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.GoodsReceiptRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (!baseFilter.PurchaseOrderId.HasValue || x.PurchaseOrderId == baseFilter.PurchaseOrderId) &&
                    (!baseFilter.WarehouseId.HasValue || x.WarehouseId == baseFilter.WarehouseId) &&
                    (!baseFilter.FromDate.HasValue || x.ReceivedAt >= baseFilter.FromDate) &&
                    (!baseFilter.ToDate.HasValue || x.ReceivedAt < baseFilter.ToDate.Value.AddDays(1)) &&
                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                        x.Number.Contains(baseFilter.SearchText) ||
                        x.PurchaseOrder!.Number.Contains(baseFilter.SearchText)),
                orderBy: q => q.OrderByDescending(x => x.Id),
                includes: x => x
                    .Include(x => x.PurchaseOrder)
                        .ThenInclude(x => x!.Supplier)
                    .Include(x => x.Warehouse)
                    .Include(x => x.ReceivedBy));

            var itemsDto = items.PagedResult.Adapt<List<GoodsReceiptDTO>>();

            return Response<PagedResponseDTO<GoodsReceiptDTO>>.SuccessResponse(
                new PagedResponseDTO<GoodsReceiptDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<GoodsReceiptDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.GoodsReceiptRepository.GetByIdAsync(id, x => x
                .Include(x => x.PurchaseOrder)
                    .ThenInclude(x => x!.Supplier)
                .Include(x => x.Warehouse)
                .Include(x => x.ReceivedBy)
                .Include(x => x.Lines)
                    .ThenInclude(x => x.Product));

            if (entity == null)
                return NotFoundResponse();

            return Response<GoodsReceiptDTO>.SuccessResponse(entity.Adapt<GoodsReceiptDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<GoodsReceiptDTO>> Create(GoodsReceiptDTO dto)
        {
            var order = await _unitOfWork.PurchaseOrderRepository.GetByIdAsync(dto.PurchaseOrderId, x => x.Include(x => x.Lines));

            if (order == null)
                return NotFoundResponse();

            if (order.StatusId is not ((int)PurchaseOrderStatusEnum.Issued or (int)PurchaseOrderStatusEnum.PartiallyReceived))
                return Response<GoodsReceiptDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidStatusTransition));

            var receivedLines = dto.Lines.Where(l => l.Quantity != 0).ToList();
            if (receivedLines.Count == 0)
                return Response<GoodsReceiptDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NoLines));

            foreach (var line in receivedLines)
            {
                var orderLine = order.Lines.FirstOrDefault(l => l.Id == line.PurchaseOrderLineId);
                if (orderLine == null || line.Quantity < 0)
                    return Response<GoodsReceiptDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidQuantity));
                if (orderLine.ReceivedQuantity + line.Quantity > orderLine.Quantity)
                    return Response<GoodsReceiptDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.ReceiveExceedsOrdered));
            }

            using var transaction = _unitOfWork.BeginTransaction();
            try
            {
                var last = await _unitOfWork.GoodsReceiptRepository.GetFirstOrDefaultAsync(x => true, orderBy: q => q.OrderByDescending(x => x.Id));

                var receipt = new GoodsReceipt
                {
                    Number = DocumentNumber.Next(DocumentNumber.GoodsReceipt, last?.Number),
                    PurchaseOrderId = order.Id,
                    WarehouseId = order.WarehouseId,
                    ReceivedById = _currentUserService.UserId,
                    ReceivedAt = dto.ReceivedAt == default ? DateTime.UtcNow : dto.ReceivedAt,
                    Notes = dto.Notes
                };

                foreach (var line in receivedLines)
                {
                    var orderLine = order.Lines.First(l => l.Id == line.PurchaseOrderLineId);
                    orderLine.ReceivedQuantity += line.Quantity;

                    receipt.Lines.Add(new GoodsReceiptLine
                    {
                        PurchaseOrderLineId = orderLine.Id,
                        ProductId = orderLine.ProductId,
                        Quantity = line.Quantity
                    });

                    await _stockService.Post(order.WarehouseId, orderLine.ProductId, line.Quantity,
                        (int)TransactionTypeEnum.GoodsReceipt, receipt.Number, order.Number);
                }

                order.StatusId = order.Lines.All(l => l.ReceivedQuantity >= l.Quantity)
                    ? (int)PurchaseOrderStatusEnum.Received
                    : (int)PurchaseOrderStatusEnum.PartiallyReceived;

                await _unitOfWork.GoodsReceiptRepository.AddAsync(receipt);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();

                return await GetByIdWithMessage(receipt.Id, TranslationKeysEnum.AddedSuccessfully);
            }
            catch
            {
                await transaction.RollbackAsync();
                return Response<GoodsReceiptDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InputError));
            }
        }
        #endregion

        #region Helpers
        private async Task<Response<GoodsReceiptDTO>> GetByIdWithMessage(int id, string key)
        {
            var response = await GetById(id);
            response.Message = _localizationService.GetLocalizedValue(key);
            return response;
        }

        private Response<GoodsReceiptDTO> NotFoundResponse()
            => Response<GoodsReceiptDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        #endregion
    }
}
