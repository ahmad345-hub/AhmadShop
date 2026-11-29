using AhmadShop.BLL.Common;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;

namespace AhmadShop.BLL
{
    public interface ICategoryService
    {
        Task<Result<object>> CreateAsync(
            CategoryRequest request,
            CancellationToken cancellationToken = default);

        Task<Result<List<CategoryResponse>>> GetAllAsync(
            CancellationToken cancellationToken = default);

        Task<Result<CategoryResponse>> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default);

        Task<Result<object>> UpdateAsync(
            int id,
            CategoryRequest request,
            CancellationToken cancellationToken = default);

        Task<Result<object>> DeleteAsync(
            int id,
            CancellationToken cancellationToken = default);
    }
}