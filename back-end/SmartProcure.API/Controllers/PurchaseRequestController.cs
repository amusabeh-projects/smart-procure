using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.PurchaseRequests;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.PurchaseRequestDTOs;

namespace SmartProcure.API.Controllers
{
    /// <summary>Every member can raise requests; who may approve, edit or cancel is checked in the service.</summary>
    public class PurchaseRequestController : ApiController
    {
        private readonly IPurchaseRequestService _purchaseRequestService;

        public PurchaseRequestController(IPurchaseRequestService purchaseRequestService)
        {
            _purchaseRequestService = purchaseRequestService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _purchaseRequestService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _purchaseRequestService.GetById(id));

        [HttpPost]
        public async Task<IActionResult> Create([FromForm] PurchaseRequestDTO dto)
            => HandleResponse(await _purchaseRequestService.Create(dto));

        [HttpPut]
        public async Task<IActionResult> Update([FromForm] PurchaseRequestDTO dto)
            => HandleResponse(await _purchaseRequestService.Update(dto));

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _purchaseRequestService.Delete(id));

        [HttpPut("update-status")]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateStatusDTO dto)
            => HandleResponse(await _purchaseRequestService.UpdateStatus(dto));
    }
}
