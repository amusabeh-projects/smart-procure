using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.Users;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.UserDTOs;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class UserController : ApiController
    {
        private readonly IUserService _userService;
        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _userService.GetAll(baseFilter));

        [HttpGet("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _userService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Create(UserDTO dto)
            => HandleResponse(await _userService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Update(UserDTO dto)
            => HandleResponse(await _userService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _userService.Delete(id));

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
            => HandleResponse(await _userService.GetProfile());

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(ProfileDTO dto)
            => HandleResponse(await _userService.UpdateProfile(dto));

        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordDTO dto)
            => HandleResponse(await _userService.ChangePassword(dto));
    }
}
