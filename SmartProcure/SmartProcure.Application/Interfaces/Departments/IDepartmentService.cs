using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.DepartmentDTOs;

namespace SmartProcure.Application.Interfaces.Departments
{
    public interface IDepartmentService
    {
        Task<Response<DepartmentDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<DepartmentDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<DepartmentDTO>> Create(DepartmentDTO dto);
        Task<Response<DepartmentDTO>> Update(DepartmentDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
