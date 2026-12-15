using SmartProcure.Application.Shared;
using SmartProcure.Domain.DTOs.LookupDTOs;

namespace SmartProcure.Application.Interfaces
{
    public interface ILookupService
    {
        Task<Response<List<LookupDTO>>> GetDropdownValuesAsync(int lookupType);
    }
}
