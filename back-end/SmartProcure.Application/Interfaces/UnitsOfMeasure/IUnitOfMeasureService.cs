using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.UnitOfMeasureDTOs;

namespace SmartProcure.Application.Interfaces.UnitsOfMeasure
{
    public interface IUnitOfMeasureService
    {
        Task<Response<UnitOfMeasureDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<UnitOfMeasureDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<UnitOfMeasureDTO>> Create(UnitOfMeasureDTO dto);
        Task<Response<UnitOfMeasureDTO>> Update(UnitOfMeasureDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
