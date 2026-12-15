using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.Users;
using SmartProcure.Domain.DTOs.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SmartProcure.API.Controllers
{
    public class AuthenticationController : ApiController
    {
        private readonly IUserService _userService;

        public AuthenticationController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginDto loginDto)
            => HandleResponse(await _userService.Login(loginDto));

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register(RegisterDto registerDto)
            => HandleResponse(await _userService.Register(registerDto));

        [HttpGet("slug-available")]
        [AllowAnonymous]
        public async Task<IActionResult> IsSlugAvailable([FromQuery] string slug)
            => HandleResponse(await _userService.IsSlugAvailable(slug));

        [HttpPost("setup-mfa")]
        [AllowAnonymous]
        public async Task<IActionResult> SetupMfa(MfaSetupRequestDto dto)
            => HandleResponse(await _userService.SetupMfa(dto));

        [HttpPost("verify-mfa")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyMfa(MfaVerifyDto dto)
            => HandleResponse(await _userService.VerifyMfa(dto));
    }
}
