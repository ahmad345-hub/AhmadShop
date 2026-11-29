
using AhmadShop.BLL;
using AhmadShop.PL.Extensions;
using AhmadShop.DAL.DTO.Requests;
using Microsoft.AspNetCore.Mvc;
using AhmadShop.BLL.Settings;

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

            return Ok(result.Data);
        }

        [HttpGet("ConfirmEmail")]
        public async Task<IActionResult> ConfirmEmail(string userId, string token)
        {
            var result = await _authService.ConfirmEmailAsync(userId, token);

            if (!result.IsSuccess)
                return result.ToErrorResponse();

            return Ok(new
            {
                Message = "Email confirmed successfully. You can now login."
            });
        }
    }
}
