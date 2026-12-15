using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.PurchaseOrders;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.PurchaseOrderDTOs;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    [Authorize(Roles = RoleNames.OwnerAdminPurchaserStorekeeper)]
    public class PurchaseOrderController : ApiController
    {
        private readonly IPurchaseOrderService _purchaseOrderService;

        public PurchaseOrderController(IPurchaseOrderService purchaseOrderService)
        {
            _purchaseOrderService = purchaseOrderService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _purchaseOrderService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _purchaseOrderService.GetById(id));

        [HttpGet("from-request/{purchaseRequestId}")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> FromRequest(int purchaseRequestId)
            => HandleResponse(await _purchaseOrderService.CreateFromRequest(purchaseRequestId));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Create(PurchaseOrderDTO dto)
            => HandleResponse(await _purchaseOrderService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Update(PurchaseOrderDTO dto)
            => HandleResponse(await _purchaseOrderService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _purchaseOrderService.Delete(id));

        [HttpPut("update-status")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusDTO dto)
            => HandleResponse(await _purchaseOrderService.UpdateStatus(dto));
    }
}
