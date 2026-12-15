using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.PurchaseOrderDTOs;

namespace SmartProcure.Application.Interfaces.PurchaseOrders
{
    public interface IPurchaseOrderService
    {
        Task<Response<PurchaseOrderDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<PurchaseOrderDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<PurchaseOrderDTO>> CreateFromRequest(int purchaseRequestId);
        Task<Response<PurchaseOrderDTO>> Create(PurchaseOrderDTO dto);
        Task<Response<PurchaseOrderDTO>> Update(PurchaseOrderDTO dto);
        Task<Response<bool>> Delete(int id);
        Task<Response<PurchaseOrderDTO>> UpdateStatus(UpdateStatusDTO dto);
    }
}
