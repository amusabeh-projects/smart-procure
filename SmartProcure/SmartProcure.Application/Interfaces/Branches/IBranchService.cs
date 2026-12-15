using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.BranchDTOs;

namespace SmartProcure.Application.Interfaces.Branches
{
    public interface IBranchService
    {
        Task<Response<BranchDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<BranchDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<BranchDTO>> Create(BranchDTO dto);
        Task<Response<BranchDTO>> Update(BranchDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
