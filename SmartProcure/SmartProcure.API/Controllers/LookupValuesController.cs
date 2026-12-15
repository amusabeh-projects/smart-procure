using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace SmartProcure.API.Controllers
{
    public class LookupValuesController : ApiController
    {
        private readonly ILookupService _lookupService;

        public LookupValuesController(ILookupService lookupService)
        {
            _lookupService = lookupService;
        }

        [HttpGet("{lookupType}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetDynamicDropdownValues(int lookupType)
           => HandleResponse(await _lookupService.GetDropdownValuesAsync(lookupType));
        
	}
}
