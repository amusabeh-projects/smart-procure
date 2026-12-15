using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.StockAdjustments;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.StockAdjustmentDTOs;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    [Authorize(Roles = RoleNames.OwnerAdminStorekeeper)]
    public class StockAdjustmentController : ApiController
    {
        private readonly IStockAdjustmentService _stockAdjustmentService;

        public StockAdjustmentController(IStockAdjustmentService stockAdjustmentService)
        {
            _stockAdjustmentService = stockAdjustmentService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _stockAdjustmentService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _stockAdjustmentService.GetById(id));

        [HttpPost]
        public async Task<IActionResult> Create(StockAdjustmentDTO dto)
            => HandleResponse(await _stockAdjustmentService.Create(dto));
    }
}
