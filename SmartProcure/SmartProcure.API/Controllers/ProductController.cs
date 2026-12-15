using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.ProductDTOs;
using SmartProcure.Application.Interfaces.Products;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class ProductController : ApiController
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _productService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _productService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Create(ProductDTO dto)
            => HandleResponse(await _productService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Update(ProductDTO dto)
            => HandleResponse(await _productService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _productService.Delete(id));
    }
}
