using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.BranchDTOs;
using SmartProcure.Application.Interfaces.Branches;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class BranchController : ApiController
    {
        private readonly IBranchService _branchService;

        public BranchController(IBranchService branchService)
        {
            _branchService = branchService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _branchService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _branchService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Create(BranchDTO dto)
            => HandleResponse(await _branchService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Update(BranchDTO dto)
            => HandleResponse(await _branchService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _branchService.Delete(id));
    }
}
