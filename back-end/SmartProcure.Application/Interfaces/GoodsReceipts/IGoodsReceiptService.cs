using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.GoodsReceiptDTOs;

namespace SmartProcure.Application.Interfaces.GoodsReceipts
{
    public interface IGoodsReceiptService
    {
        Task<Response<GoodsReceiptDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<GoodsReceiptDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<GoodsReceiptDTO>> Create(GoodsReceiptDTO dto);
    }
}
