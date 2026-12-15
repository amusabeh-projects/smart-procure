using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.ProductCategoryDTOs;
using SmartProcure.Application.Interfaces.ProductCategories;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class ProductCategoryController : ApiController
    {
        private readonly IProductCategoryService _productCategoryService;

        public ProductCategoryController(IProductCategoryService productCategoryService)
        {
            _productCategoryService = productCategoryService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] BaseFilter baseFilter)
            => HandleResponse(await _productCategoryService.GetAll(baseFilter));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
            => HandleResponse(await _productCategoryService.GetById(id));

        [HttpPost]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Create(ProductCategoryDTO dto)
            => HandleResponse(await _productCategoryService.Create(dto));

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Update(ProductCategoryDTO dto)
            => HandleResponse(await _productCategoryService.Update(dto));

        [HttpDelete("{id}")]
        [Authorize(Roles = RoleNames.OwnerAdminPurchaser)]
        public async Task<IActionResult> Delete(int id)
            => HandleResponse(await _productCategoryService.Delete(id));
    }
}
