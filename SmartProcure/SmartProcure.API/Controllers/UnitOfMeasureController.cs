using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.UnitOfMeasureDTOs;
using SmartProcure.Application.Interfaces.UnitsOfMeasure;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class UnitOfMeasureController : ApiController
    {
        private readonly IUnitOfMeasureService _unitOfMeasureService;

        public UnitOfMeasureController(IUnitOfMeasureService unitOfMeasureService)
        {
            _unitOfMeasureService = unitOfMeasureService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _unitOfMeasureService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _unitOfMeasureService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Create(UnitOfMeasureDTO dto)
            => HandleResponse(await _unitOfMeasureService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Update(UnitOfMeasureDTO dto)
            => HandleResponse(await _unitOfMeasureService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _unitOfMeasureService.Delete(id));
    }
}
