using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.SupplierDTOs;

namespace SmartProcure.Application.Interfaces.Suppliers
{
    public interface ISupplierService
    {
        Task<Response<SupplierDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<SupplierDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<SupplierDTO>> Create(SupplierDTO dto);
        Task<Response<SupplierDTO>> Update(SupplierDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
