
using AhmadShop.BLL.Common;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;

namespace AhmadShop.BLL
{
    public interface IAuthService
    {
        Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request);

        Task<Result<AuthTokens>> LoginAsync(LoginRequest request);

        Task<Result<string>> RefreshAsync(string refreshToken);

        Task<Result<bool>> ConfirmEmailAsync(string userId, string token);

        Task<Result<bool>> LogoutAsync(string refreshToken);
    }
}
