using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;

namespace AhmadShop.BLL
{
    public interface IUserManagmentService
    {
        Task<List<UserResponse>> GetAllUsersAsync();
        Task<UserDetailsResponse?> GetUserDetailsAsync(string userId);
        Task ChangeRoleAsync(string userId, ChangeRoleRequest request);
        Task BlockUserAsync(string userId);
        Task UnblockUserAsync(string userId);
    }
}