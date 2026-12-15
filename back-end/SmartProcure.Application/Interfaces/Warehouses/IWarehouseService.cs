using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.WarehouseDTOs;

namespace SmartProcure.Application.Interfaces.Warehouses
{
    public interface IWarehouseService
    {
        Task<Response<WarehouseDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<WarehouseDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<WarehouseDTO>> Create(WarehouseDTO dto);
        Task<Response<WarehouseDTO>> Update(WarehouseDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
