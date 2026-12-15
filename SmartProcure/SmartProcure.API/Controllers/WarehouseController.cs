using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.WarehouseDTOs;
using SmartProcure.Application.Interfaces.Warehouses;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class WarehouseController : ApiController
    {
        private readonly IWarehouseService _warehouseService;

        public WarehouseController(IWarehouseService warehouseService)
        {
            _warehouseService = warehouseService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _warehouseService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _warehouseService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Create(WarehouseDTO dto)
            => HandleResponse(await _warehouseService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Update(WarehouseDTO dto)
            => HandleResponse(await _warehouseService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _warehouseService.Delete(id));
    }
}
