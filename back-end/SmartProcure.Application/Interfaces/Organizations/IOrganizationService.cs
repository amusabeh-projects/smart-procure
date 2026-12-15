using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.OrganizationDTOs;
using SmartProcure.Domain.Enums;

namespace SmartProcure.Application.Interfaces.Organizations
{
    public interface IOrganizationService
    {
        Task<Response<OrganizationDTO>> GetCurrent();
        Task<Response<OrganizationDTO>> Update(OrganizationDTO dto);
        Task<Response<bool>> CompleteSetup();
        Task<bool> IsWithinPlanLimit(PlanLimitType limitType);
    }
}
