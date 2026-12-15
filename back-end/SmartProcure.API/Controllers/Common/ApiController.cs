using SmartProcure.Application.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartProcure.API.Controllers.Common
{
    [Authorize]
    [ApiController]
    [Route("api/v1/[controller]")]
    public class ApiController : ControllerBase
    {
        protected IActionResult HandleResponse<T>(Response<T> response)
            => !response.Success ? BadRequest(response) : Ok(response);
        
    }
}
