using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.DashboardDTOs;

namespace SmartProcure.Application.Interfaces.Dashboard
{
    public interface IDashboardService
    {
        Task<Response<DashboardSummaryDTO>> GetSummary();
    }
}
