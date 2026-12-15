using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Stock;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.StockDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace SmartProcure.Application.Services.Stock
{
    public class StockService : IStockService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly ICurrentUserService _currentUserService;

        public StockService(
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
        public async Task<Response<PagedResponseDTO<StockBalanceDTO>>> GetBalances(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.StockBalanceRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (!baseFilter.WarehouseId.HasValue || x.WarehouseId == baseFilter.WarehouseId) &&
                    (!baseFilter.ProductId.HasValue || x.ProductId == baseFilter.ProductId) &&
                    (!baseFilter.CategoryId.HasValue || x.Product!.CategoryId == baseFilter.CategoryId) &&
                    (baseFilter.IsLowStock != true || (x.Product!.MinimumStock > 0 && x.Quantity <= x.Product.MinimumStock)) &&
                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                        x.Product!.Sku.Contains(baseFilter.SearchText) ||
                        x.Product.Name.Contains(baseFilter.SearchText) ||
                        (x.Product.NameAr != null && x.Product.NameAr.Contains(baseFilter.SearchText))),
                orderBy: q => q.OrderBy(x => x.Product!.Name),
                includes: x => x
                    .Include(x => x.Warehouse)
                    .Include(x => x.Product)
                        .ThenInclude(x => x!.UnitOfMeasure));

            var itemsDto = items.PagedResult.Adapt<List<StockBalanceDTO>>();

            return Response<PagedResponseDTO<StockBalanceDTO>>.SuccessResponse(
                new PagedResponseDTO<StockBalanceDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<PagedResponseDTO<StockTransactionDTO>>> GetTransactions(BaseFilter baseFilter)
        {
            var items = await _unitOfWork.StockTransactionRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (!baseFilter.WarehouseId.HasValue || x.WarehouseId == baseFilter.WarehouseId) &&
                    (!baseFilter.ProductId.HasValue || x.ProductId == baseFilter.ProductId) &&
                    (!baseFilter.StatusId.HasValue || x.TransactionTypeId == baseFilter.StatusId) &&
                    (!baseFilter.FromDate.HasValue || x.CreatedAt >= baseFilter.FromDate) &&
                    (!baseFilter.ToDate.HasValue || x.CreatedAt < baseFilter.ToDate.Value.AddDays(1)) &&
                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                        x.ReferenceNumber.Contains(baseFilter.SearchText) ||
                        x.Product!.Sku.Contains(baseFilter.SearchText) ||
                        x.Product.Name.Contains(baseFilter.SearchText)),
                orderBy: q => q.OrderByDescending(x => x.Id),
                includes: x => x
                    .Include(x => x.Warehouse)
                    .Include(x => x.Product)
                    .Include(x => x.TransactionType)
                    .Include(x => x.User));

            var itemsDto = items.PagedResult.Adapt<List<StockTransactionDTO>>();

            return Response<PagedResponseDTO<StockTransactionDTO>>.SuccessResponse(
                new PagedResponseDTO<StockTransactionDTO> { Records = itemsDto, Count = items.TotalCount },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<bool> Post(int warehouseId, int productId, decimal quantity, int transactionTypeId, string referenceNumber, string? notes = null)
        {
            var balance = await _unitOfWork.StockBalanceRepository.GetFirstOrDefaultAsync(x => x.WarehouseId == warehouseId && x.ProductId == productId);

            if (balance == null)
            {
                balance = new StockBalance { WarehouseId = warehouseId, ProductId = productId, Quantity = 0 };
                await _unitOfWork.StockBalanceRepository.AddAsync(balance);
            }

            if (balance.Quantity + quantity < 0)
                return false;

            balance.Quantity += quantity;

            await _unitOfWork.StockTransactionRepository.AddAsync(new StockTransaction
            {
                WarehouseId = warehouseId,
                ProductId = productId,
                TransactionTypeId = transactionTypeId,
                Quantity = quantity,
                BalanceAfter = balance.Quantity,
                ReferenceNumber = referenceNumber,
                UserId = _currentUserService.UserId,
                Notes = notes
            });

            return true;
        }
        #endregion
    }
}
