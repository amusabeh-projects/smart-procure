using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.StockAdjustmentDTOs;

namespace SmartProcure.Application.Interfaces.StockAdjustments
{
    public interface IStockAdjustmentService
    {
        Task<Response<StockAdjustmentDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<StockAdjustmentDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<StockAdjustmentDTO>> Create(StockAdjustmentDTO dto);
    }
}
