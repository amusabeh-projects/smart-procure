using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.SupplierDTOs;
using SmartProcure.Application.Interfaces.Suppliers;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class SupplierController : ApiController
    {
        private readonly ISupplierService _supplierService;

        public SupplierController(ISupplierService supplierService)
        {
            _supplierService = supplierService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _supplierService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _supplierService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Create(SupplierDTO dto)
            => HandleResponse(await _supplierService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Update(SupplierDTO dto)
            => HandleResponse(await _supplierService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _supplierService.Delete(id));
    }
}
