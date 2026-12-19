
using AhmadShop.BLL;
using AhmadShop.BLL.Common;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;
using AhmadShop.PL.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace AhmadShop.PL.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("Register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            var result = await _authService.RegisterAsync(request);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(result.Data);
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var result = await _authService.LoginAsync(request);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            var tokens = result.Data;

            SetRefreshTokenCookies(
                tokens.RefreshToken,
                tokens.RefreshTokenExpiresAt);

            return Ok(new LoginResponse
            {
                Token = tokens.AccessToken
            });
        }

        [HttpPost("Refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = Request.Cookies["refreshToken"];

            if (string.IsNullOrEmpty(refreshToken))
            {
                return Unauthorized(new
                {
                    Errors = new[] { "Refresh token is missing." }
                });
            }

            var result = await _authService.RefreshAsync(refreshToken);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(new LoginResponse
            {
                Token = result.Data
            });
        }

        [HttpPost("Logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refreshToken"];

            Response.Cookies.Delete("refreshToken", new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api/Auth"
            });

            if (!string.IsNullOrEmpty(refreshToken))
            {
                var result = await _authService.LogoutAsync(refreshToken);

                if (!result.IsSuccess)
                    return result.ToErrorResponse();
            }

            return Ok(new
            {
                Message = "Logged out successfully."
            });
        }

        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail(
            string userId,
            string token)
        {
            var result = await _authService.ConfirmEmailAsync(userId, token);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(new
            {
                Message = "Email confirmed successfully."
            });
        }

        private void SetRefreshTokenCookies(
            string refreshToken,
            DateTime expiresAt)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = expiresAt,
                Path = "/api/Auth"
            };

            Response.Cookies.Append(
                "refreshToken",
                refreshToken,
                cookieOptions);
        }
    }
}
