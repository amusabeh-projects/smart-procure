using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.DepartmentDTOs;
using SmartProcure.Application.Interfaces.Departments;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class DepartmentController : ApiController
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _departmentService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _departmentService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Create(DepartmentDTO dto)
            => HandleResponse(await _departmentService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Update(DepartmentDTO dto)
            => HandleResponse(await _departmentService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _departmentService.Delete(id));
    }
}
