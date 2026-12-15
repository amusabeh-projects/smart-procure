using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.ProductDTOs;

namespace SmartProcure.Application.Interfaces.Products
{
    public interface IProductService
    {
        Task<Response<ProductDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<ProductDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<ProductDTO>> Create(ProductDTO dto);
        Task<Response<ProductDTO>> Update(ProductDTO dto);
        Task<Response<bool>> Delete(int id);
    }
}
