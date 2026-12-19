using AhmadShop.BLL.Common;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;
using AhmadShop.DAL.Model;
using AhmadShop.DAL.Repositires;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;

namespace AhmadShop.BLL
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ITokenService _tokenService;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;
        private readonly IUnitofwork _unitOfWork;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<AuthService> logger,
            IUnitofwork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request)
        {
            if (request.Password != request.ConfirmPassword)
            {
                return Result<RegisterResponse>.Validation(
                    ["Password and Confirm Password do not match."]);
            }

            var existingEmail = await _userManager.FindByEmailAsync(request.Email);

            if (existingEmail is not null)
            {
                return Result<RegisterResponse>.Conflict(
                    ["Email is already registered."]);
            }

            var existingUserName = await _userManager.FindByNameAsync(request.UserName);

            if (existingUserName is not null)
            {
                return Result<RegisterResponse>.Conflict(
                    ["Username is already taken."]);
            }

            var user = new ApplicationUser
            {
                FullName = request.FullName,
                Email = request.Email,
                UserName = request.UserName,
                PhoneNumber = request.PhoneNumber
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);

            if (!createResult.Succeeded)
            {
                var errors = createResult.Errors
                    .Select(e => e.Description)
                    .ToList();

                return Result<RegisterResponse>.Validation(errors);
            }

            await _userManager.AddToRoleAsync(user, "User");

            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            var appUrl = _configuration["AppUrl"];

            var confirmationLink =
                $"{appUrl}/api/Auth/ConfirmEmail?userId={user.Id}&token={WebUtility.UrlEncode(token)}";

            await _emailService.SendEmailAsync(
                user.Email!,
                "Confirm Your Email",
                $"Please confirm your email by clicking this link: {confirmationLink}");

            _logger.LogInformation(
                "User registered successfully with ID {UserId}.",
                user.Id);

            return Result<RegisterResponse>.Success(new RegisterResponse());
        }

        public async Task<Result<bool>> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
            {
                return Result<bool>.NotFound(["User not found."]);
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
            {
                var errors = result.Errors
                    .Select(e => e.Description)
                    .ToList();

                return Result<bool>.Validation(errors);
            }

            _logger.LogInformation(
                "Email confirmed successfully for user {UserId}.",
                userId);

            return Result<bool>.Success(true);
        }

        public async Task<Result<AuthTokens>> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user is null)
            {
                return Result<AuthTokens>.UAuthorized(
                    ["Invalid email or password."]);
            }

            var signInResult = await _signInManager.PasswordSignInAsync(
                user,
                request.Password,
                false,
                true);

            if (signInResult.IsLockedOut)
            {
                return Result<AuthTokens>.Forbidden(
                    ["Your account is locked. Please try again later."]);
            }

            if (!signInResult.Succeeded)
            {
                return Result<AuthTokens>.UAuthorized(
                    ["Invalid email or password."]);
            }

            if (!user.EmailConfirmed)
            {
                return Result<AuthTokens>.Forbidden(
                    ["Please confirm your email before logging in."]);
            }

            var accessToken = await _tokenService.GenerateToken(user);

            var refreshToken = _tokenService.GenerateRefreshToken();

            var refreshTokenDuration = _configuration.GetValue<int>(
                "Jwt:RefreshTokenDurationInDays");

            var refreshTokenExpiresAt = DateTime.UtcNow.AddDays(
                refreshTokenDuration);

            var refreshTokenEntity = new RefreshToken
            {
                TokenHash = _tokenService.HashToken(refreshToken),
                UserId = user.Id,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = refreshTokenExpiresAt
            };

            await _unitOfWork.RefreshTokens.CreateAsync(refreshTokenEntity);

            await _unitOfWork.SaveChangeAsync();

            _logger.LogInformation(
                "User logged in successfully with ID {UserId}.",
                user.Id);

            return Result<AuthTokens>.Success(new AuthTokens
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                RefreshTokenExpiresAt = refreshTokenExpiresAt
            });
        }

        public async Task<Result<string>> RefreshAsync(string refreshToken)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);

            var storedToken = await _unitOfWork.RefreshTokens.GetOneAsync(
                filter: t => t.TokenHash == tokenHash,
                includes: [t => t.User]
            );

            if (storedToken is null || !storedToken.IsActive)
            {
                _logger.LogWarning(
                    "Refresh failed: Invalid or expired refresh token.");

                return Result<string>.UAuthorized(
                    ["Invalid or expired refresh token."]);
            }

            var accessToken = await _tokenService.GenerateToken(
                storedToken.User);

            _logger.LogInformation(
                "Access token refreshed successfully for user {UserId}.",
                storedToken.UserId);

            return Result<string>.Success(accessToken);
        }

        public async Task<Result<bool>> LogoutAsync(string refreshToken)
        {
            var tokenHash = _tokenService.HashToken(refreshToken);

            var storedToken = await _unitOfWork.RefreshTokens.GetOneAsync(
                filter: t => t.TokenHash == tokenHash
            );

            if (storedToken is null || !storedToken.IsActive)
            {
                _logger.LogWarning(
                    "Logout failed: Invalid or inactive refresh token.");

                return Result<bool>.UAuthorized(
                    ["Invalid or expired refresh token."]);
            }

            storedToken.RevokedAt = DateTime.UtcNow;

            await _unitOfWork.RefreshTokens.UpdateAsync(storedToken);

            await _unitOfWork.SaveChangeAsync();

            _logger.LogInformation(
                "User logged out successfully with ID {UserId}.",
                storedToken.UserId);

            return Result<bool>.Success(true);
        }
    }
}