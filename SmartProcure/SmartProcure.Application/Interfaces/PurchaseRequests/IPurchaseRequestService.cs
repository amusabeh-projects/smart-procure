using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.PurchaseRequestDTOs;

namespace SmartProcure.Application.Interfaces.PurchaseRequests
{
    public interface IPurchaseRequestService
    {
        Task<Response<PurchaseRequestDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<PurchaseRequestDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<PurchaseRequestDTO>> Create(PurchaseRequestDTO dto);
        Task<Response<PurchaseRequestDTO>> Update(PurchaseRequestDTO dto);
        Task<Response<bool>> Delete(int id);
        Task<Response<PurchaseRequestDTO>> UpdateStatus(UpdateStatusDTO dto);
    }
}
