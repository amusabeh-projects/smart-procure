using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.StockDTOs;

namespace SmartProcure.Application.Interfaces.Stock
{
    public interface IStockService
    {
        Task<Response<PagedResponseDTO<StockBalanceDTO>>> GetBalances(BaseFilter baseFilter);
        Task<Response<PagedResponseDTO<StockTransactionDTO>>> GetTransactions(BaseFilter baseFilter);

        /// <summary>
        /// The only way stock changes: updates the balance and appends a transaction (not saved; the caller saves).
        /// Returns false when the movement would make stock negative.
        /// </summary>
        Task<bool> Post(int warehouseId, int productId, decimal quantity, int transactionTypeId, string referenceNumber, string? notes = null);
    }
}
