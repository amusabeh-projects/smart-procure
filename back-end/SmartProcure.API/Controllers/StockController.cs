using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.Stock;
using SmartProcure.Domain.Common;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    [Authorize(Roles = RoleNames.OwnerAdminPurchaserStorekeeper)]
    public class StockController : ApiController
    {
        private readonly IStockService _stockService;

        public StockController(IStockService stockService)
        {
            _stockService = stockService;
        }

        [HttpGet("balances")]
        public async Task<IActionResult> GetBalances([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _stockService.GetBalances(baseFilter));

        [HttpGet("transactions")]
        public async Task<IActionResult> GetTransactions([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _stockService.GetTransactions(baseFilter));
    }
}
