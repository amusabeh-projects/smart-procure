using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.GoodsReceipts;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.GoodsReceiptDTOs;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    [Authorize(Roles = RoleNames.OwnerAdminPurchaserStorekeeper)]
    public class GoodsReceiptController : ApiController
    {
        private readonly IGoodsReceiptService _goodsReceiptService;

        public GoodsReceiptController(IGoodsReceiptService goodsReceiptService)
        {
            _goodsReceiptService = goodsReceiptService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _goodsReceiptService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _goodsReceiptService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdminStorekeeper)]
        public async Task<IActionResult> Create(GoodsReceiptDTO dto)
            => HandleResponse(await _goodsReceiptService.Create(dto));
    }
}
