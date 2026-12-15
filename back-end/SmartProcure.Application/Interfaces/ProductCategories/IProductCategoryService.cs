using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.ProductCategoryDTOs;

namespace SmartProcure.Application.Interfaces.ProductCategories
{
    public interface IProductCategoryService
    {
        Task<Response<ProductCategoryDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<ProductCategoryDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<ProductCategoryDTO>> Create(ProductCategoryDTO dto);
        Task<Response<ProductCategoryDTO>> Update(ProductCategoryDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
