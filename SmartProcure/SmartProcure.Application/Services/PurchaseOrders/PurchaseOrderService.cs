using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.PurchaseOrders;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.PurchaseOrderDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace SmartProcure.Application.Services.PurchaseOrders
{
    public class PurchaseOrderService : IPurchaseOrderService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;

        public PurchaseOrderService(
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
        public async Task<Response<PagedResponseDTO<PurchaseOrderDTO>>> GetAll(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.PurchaseOrderRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (!baseFilter.StatusId.HasValue || x.StatusId == baseFilter.StatusId) &&
                    (!baseFilter.SupplierId.HasValue || x.SupplierId == baseFilter.SupplierId) &&
                    (!baseFilter.BranchId.HasValue || x.BranchId == baseFilter.BranchId) &&
                    (!baseFilter.WarehouseId.HasValue || x.WarehouseId == baseFilter.WarehouseId) &&
                    (!baseFilter.FromDate.HasValue || x.OrderDate >= baseFilter.FromDate) &&
                    (!baseFilter.ToDate.HasValue || x.OrderDate < baseFilter.ToDate.Value.AddDays(1)) &&
                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                        x.Number.Contains(baseFilter.SearchText) ||
                        x.Supplier!.Name.Contains(baseFilter.SearchText)),
                orderBy: q => q.OrderByDescending(x => x.Id),
                includes: x => x
                    .Include(x => x.Supplier)
                    .Include(x => x.PurchaseRequest)
                    .Include(x => x.Branch)
                    .Include(x => x.Warehouse)
                    .Include(x => x.Status)
                    .Include(x => x.Currency));

            var itemsDto = items.PagedResult.Adapt<List<PurchaseOrderDTO>>();

            return Response<PagedResponseDTO<PurchaseOrderDTO>>.SuccessResponse(
                new PagedResponseDTO<PurchaseOrderDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<PurchaseOrderDTO>> GetById(int id)
        {
            var entity = await _unitOfWork.PurchaseOrderRepository.GetByIdAsync(id, DetailIncludes);

            if (entity == null)
                return NotFoundResponse();

            return Response<PurchaseOrderDTO>.SuccessResponse(entity.Adapt<PurchaseOrderDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        /// <summary>A draft order prefilled from an approved request (not saved). The purchaser picks the supplier and prices.</summary>
        public async Task<Response<PurchaseOrderDTO>> CreateFromRequest(int purchaseRequestId)
        {
            var request = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(purchaseRequestId, x => x
                .Include(x => x.Lines)
                    .ThenInclude(x => x.Product));

            if (request == null)
                return NotFoundResponse();

            if (request.StatusId != (int)RequestStatusEnum.Approved)
                return Response<PurchaseOrderDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidStatusTransition));

            var warehouse = await _unitOfWork.WarehouseRepository.GetFirstOrDefaultAsync(x => x.BranchId == request.BranchId && x.IsActive);
            var tenant = await _unitOfWork.TenantRepository.GetByIdAsync(_currentUserService.TenantId);

            var dto = new PurchaseOrderDTO
            {
                PurchaseRequestId = request.Id,
                PurchaseRequestNumber = request.Number,
                BranchId = request.BranchId,
                WarehouseId = warehouse?.Id ?? 0,
                CurrencyId = tenant?.CurrencyId ?? 0,
                OrderDate = DateTime.UtcNow.Date,
                ExpectedDate = request.RequiredDate,
                StatusId = (int)PurchaseOrderStatusEnum.Draft,
                Lines = request.Lines.Select(l => new PurchaseOrderLineDTO
                {
                    ProductId = l.ProductId,
                    ProductName = l.Product?.Name,
                    ProductSku = l.Product?.Sku,
                    Quantity = l.Quantity,
                    UnitPrice = l.Product?.LastPurchasePrice > 0 ? l.Product.LastPurchasePrice : l.EstimatedUnitPrice,
                    LineTotal = l.Quantity * (l.Product?.LastPurchasePrice > 0 ? l.Product.LastPurchasePrice : l.EstimatedUnitPrice)
                }).ToList()
            };

            return Response<PurchaseOrderDTO>.SuccessResponse(dto, _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<PurchaseOrderDTO>> Create(PurchaseOrderDTO dto)
        {
            var error = await Validate(dto);
            if (error != null)
                return Response<PurchaseOrderDTO>.FailureResponse(error);

            PurchaseRequest? request = null;
            if (dto.PurchaseRequestId.HasValue)
            {
                request = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(dto.PurchaseRequestId.Value);
                if (request == null || request.StatusId != (int)RequestStatusEnum.Approved)
                    return Response<PurchaseOrderDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidStatusTransition));
            }

            var warehouse = await _unitOfWork.WarehouseRepository.GetByIdAsync(dto.WarehouseId);
            var last = await _unitOfWork.PurchaseOrderRepository.GetFirstOrDefaultAsync(x => true, orderBy: q => q.OrderByDescending(x => x.Id));

            var entity = new PurchaseOrder
            {
                Number = DocumentNumber.Next(DocumentNumber.PurchaseOrder, last?.Number),
                SupplierId = dto.SupplierId,
                PurchaseRequestId = dto.PurchaseRequestId,
                BranchId = warehouse!.BranchId,
                WarehouseId = dto.WarehouseId,
                StatusId = (int)PurchaseOrderStatusEnum.Draft,
                CurrencyId = dto.CurrencyId,
                OrderDate = dto.OrderDate == default ? DateTime.UtcNow.Date : dto.OrderDate,
                ExpectedDate = dto.ExpectedDate,
                Notes = dto.Notes,
                CreatedById = _currentUserService.UserId,
                Lines = dto.Lines.Select(ToLine).ToList()
            };
            entity.TotalAmount = entity.Lines.Sum(l => l.Quantity * l.UnitPrice);

            await _unitOfWork.PurchaseOrderRepository.AddAsync(entity);

            // The request is now being ordered; cancelling or deleting the order puts it back to Approved.
            if (request != null)
            {
                request.StatusId = (int)RequestStatusEnum.Ordered;
                _unitOfWork.PurchaseRequestRepository.Update(request);
            }

            await _unitOfWork.SaveChangesAsync();

            return await GetByIdWithMessage(entity.Id, TranslationKeysEnum.AddedSuccessfully);
        }

        public async Task<Response<PurchaseOrderDTO>> Update(PurchaseOrderDTO dto)
        {
            var entity = await _unitOfWork.PurchaseOrderRepository.GetByIdAsync(dto.Id, x => x.Include(x => x.Lines));

            if (entity == null)
                return NotFoundResponse();

            if (entity.StatusId != (int)PurchaseOrderStatusEnum.Draft)
                return Response<PurchaseOrderDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.OnlyDraftCanBeEdited));

            var error = await Validate(dto);
            if (error != null)
                return Response<PurchaseOrderDTO>.FailureResponse(error);

            var warehouse = await _unitOfWork.WarehouseRepository.GetByIdAsync(dto.WarehouseId);

            entity.SupplierId = dto.SupplierId;
            entity.WarehouseId = dto.WarehouseId;
            entity.BranchId = warehouse!.BranchId;
            entity.CurrencyId = dto.CurrencyId;
            entity.OrderDate = dto.OrderDate == default ? entity.OrderDate : dto.OrderDate;
            entity.ExpectedDate = dto.ExpectedDate;
            entity.Notes = dto.Notes;

            _unitOfWork.PurchaseOrderLineRepository.DeleteRange(entity.Lines.ToList());
            var lines = dto.Lines.Select(ToLine).ToList();
            foreach (var line in lines)
            {
                line.PurchaseOrderId = entity.Id;
                await _unitOfWork.PurchaseOrderLineRepository.AddAsync(line);
            }
            entity.TotalAmount = lines.Sum(l => l.Quantity * l.UnitPrice);

            await _unitOfWork.SaveChangesAsync();

            return await GetByIdWithMessage(entity.Id, TranslationKeysEnum.UpdatedSuccessfully);
        }

        public async Task<Response<bool>> Delete(int id)
        {
            var entity = await _unitOfWork.PurchaseOrderRepository.GetByIdAsync(id);

            if (entity == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            if (entity.StatusId != (int)PurchaseOrderStatusEnum.Draft)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.OnlyDraftCanBeEdited));

            await ReleaseRequest(entity);
            _unitOfWork.PurchaseOrderRepository.Delete(id);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }

        /// <summary>Draft → Issued, and Draft/Issued (nothing received yet) → Cancelled. Receiving sets the other statuses.</summary>
        public async Task<Response<PurchaseOrderDTO>> UpdateStatus(UpdateStatusDTO dto)
        {
            var entity = await _unitOfWork.PurchaseOrderRepository.GetByIdAsync(dto.Id, x => x
                .Include(x => x.Lines)
                    .ThenInclude(x => x.Product));

            if (entity == null)
                return NotFoundResponse();

            var from = (PurchaseOrderStatusEnum)entity.StatusId;
            var to = (PurchaseOrderStatusEnum)dto.StatusId;
            var nothingReceived = entity.Lines.All(l => l.ReceivedQuantity == 0);

            var allowed = to switch
            {
                PurchaseOrderStatusEnum.Issued => from == PurchaseOrderStatusEnum.Draft && entity.Lines.Any(),
                PurchaseOrderStatusEnum.Cancelled => from is PurchaseOrderStatusEnum.Draft or PurchaseOrderStatusEnum.Issued && nothingReceived,
                _ => false
            };

            if (!allowed)
                return Response<PurchaseOrderDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidStatusTransition));

            entity.StatusId = dto.StatusId;

            if (to == PurchaseOrderStatusEnum.Issued)
            {
                entity.IssuedAt = DateTime.UtcNow;
                foreach (var line in entity.Lines.Where(l => l.Product != null))
                    line.Product!.LastPurchasePrice = line.UnitPrice;
            }
            else
            {
                entity.Notes = string.IsNullOrWhiteSpace(dto.Reason) ? entity.Notes : $"{entity.Notes}\n{dto.Reason}".Trim();
                await ReleaseRequest(entity);
            }

            _unitOfWork.PurchaseOrderRepository.Update(entity);
            await _unitOfWork.SaveChangesAsync();

            return await GetByIdWithMessage(entity.Id, TranslationKeysEnum.UpdatedSuccessfully);
        }
        #endregion

        #region Helpers
        private static Func<IQueryable<PurchaseOrder>, IIncludableQueryable<PurchaseOrder, object>> DetailIncludes => x => x
            .Include(x => x.Supplier)
            .Include(x => x.PurchaseRequest)
            .Include(x => x.Branch)
            .Include(x => x.Warehouse)
            .Include(x => x.Status)
            .Include(x => x.Currency)
            .Include(x => x.CreatedBy)
            .Include(x => x.Lines)
                .ThenInclude(x => x.Product);

        private async Task<string?> Validate(PurchaseOrderDTO dto)
        {
            if (dto.Lines == null || dto.Lines.Count == 0)
                return _localizationService.GetLocalizedValue(TranslationKeysEnum.NoLines);

            if (dto.Lines.Any(l => l.Quantity <= 0 || l.UnitPrice < 0))
                return _localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidQuantity);

            if (!await _unitOfWork.SupplierRepository.AnyAsync(x => x.Id == dto.SupplierId && x.StatusId == (int)SupplierStatusEnum.Active)
                || !await _unitOfWork.WarehouseRepository.AnyAsync(x => x.Id == dto.WarehouseId)
                || !await _unitOfWork.CurrencyRepository.AnyAsync(x => x.Id == dto.CurrencyId))
                return _localizationService.GetLocalizedValue(TranslationKeysEnum.RequiredFields);

            var productIds = dto.Lines.Select(l => l.ProductId).Distinct().ToList();
            if (await _unitOfWork.ProductRepository.GetCountAsync(x => productIds.Contains(x.Id)) != productIds.Count)
                return _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound);

            return null;
        }

        private static PurchaseOrderLine ToLine(PurchaseOrderLineDTO l) => new()
        {
            ProductId = l.ProductId,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice
        };

        private async Task ReleaseRequest(PurchaseOrder entity)
        {
            if (!entity.PurchaseRequestId.HasValue)
                return;

            var request = await _unitOfWork.PurchaseRequestRepository.GetByIdAsync(entity.PurchaseRequestId.Value);
            if (request != null && request.StatusId == (int)RequestStatusEnum.Ordered)
            {
                request.StatusId = (int)RequestStatusEnum.Approved;
                _unitOfWork.PurchaseRequestRepository.Update(request);
            }
        }

        private async Task<Response<PurchaseOrderDTO>> GetByIdWithMessage(int id, string key)
        {
            var response = await GetById(id);
            response.Message = _localizationService.GetLocalizedValue(key);
            return response;
        }

        private Response<PurchaseOrderDTO> NotFoundResponse()
            => Response<PurchaseOrderDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        #endregion
    }
}
