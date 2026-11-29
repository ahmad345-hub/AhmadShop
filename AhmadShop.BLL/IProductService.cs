using AhmadShop.BLL.Common;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;

namespace AhmadShop.BLL
{
    public interface IProductService
    {
        Task<Result<ProductResponse>> CreateAsync(
            ProductRequest request,
            CancellationToken cancellationToken = default);

        Task<Result<List<ProductResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<Result<ProductResponse>> GetByIdAsync(
            int id);

        Task<Result<ProductResponse>> UpdateAsync(
            int id,
            ProductRequest request,
            CancellationToken cancellationToken = default);

        Task<Result<object>> DeleteAsync(int id);
    }
}