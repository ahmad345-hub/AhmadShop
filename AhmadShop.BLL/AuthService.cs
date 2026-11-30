
using AhmadShop.BLL.Common;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.DTO.Response;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.Model;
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

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request)
        {
            if (request.Password != request.ConfirmPassword)
            {
                _logger.LogWarning("Registration failed: Passwords do not match.");

                return Result<RegisterResponse>.Validation(
                    ["Password and Confirm Password do not match."]);
            }

            var existingEmail = await _userManager.FindByEmailAsync(request.Email);

            if (existingEmail != null)
            {
                _logger.LogWarning("Registration failed: Email already exists.");

                return Result<RegisterResponse>.Conflict(
                    ["Email already exists."]);
            }

            var existingUserName = await _userManager.FindByNameAsync(request.UserName);

            if (existingUserName != null)
            {
                _logger.LogWarning("Registration failed: Username already exists.");

                return Result<RegisterResponse>.Conflict(
                    ["Username already exists."]);
            }

            var user = new ApplicationUser
            {
                FullName = request.FullName,
                Email = request.Email,
                UserName = request.UserName,
                PhoneNumber = request.PhoneNumber
            };

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                _logger.LogWarning("User registration failed.");

                return Result<RegisterResponse>.Validation(
                    result.Errors.Select(e => e.Description).ToList());
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "User");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                _logger.LogError(
                    "Failed to assign User role to newly registered user {UserId}.",
                    user.Id);

                return Result<RegisterResponse>.Validation(
                    roleResult.Errors.Select(e => e.Description).ToList());
            }

            // Generate Email Confirmation Token
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

            // Create Confirmation Link
            var appUrl = _configuration["AppUrl"];

            var confirmationLink =
                $"{appUrl}/api/Auth/ConfirmEmail?userId={user.Id}&token={WebUtility.UrlEncode(token)}";

            // Send Confirmation Email
            var emailBody = $@"
                <h2>Welcome to AhmadShop!</h2>
                <p>Please confirm your email address by clicking the link below:</p>
                <a href='{confirmationLink}'>Confirm Email</a>
            ";

            await _emailService.SendEmailAsync(
                user.Email!,
                "Confirm Your Email - AhmadShop",
                emailBody);

            var response = new RegisterResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                UserName = user.UserName,
                PhoneNumber = user.PhoneNumber
            };

            _logger.LogInformation(
                "User registered successfully with ID {UserId}.",
                user.Id);

            return Result<RegisterResponse>.Success(response);
        }

        public async Task<Result<bool>> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                _logger.LogWarning(
                    "Email confirmation failed: User {UserId} not found.",
                    userId);

                return Result<bool>.NotFound(["User not found."]);
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Email confirmation failed for user {UserId}.",
                    userId);

                return Result<bool>.Validation(
                    result.Errors.Select(e => e.Description).ToList());
            }

            _logger.LogInformation(
                "Email confirmed successfully for user {UserId}.",
                userId);

            return Result<bool>.Success(true);
        }

        public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user == null)
            {
                _logger.LogWarning("Login failed: User was not found.");

                return Result<LoginResponse>.UAuthorized(
                    ["Invalid email or password."]);
            }

            var result = await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                _logger.LogWarning(
                    "Login failed: Account is locked for user {UserId}.",
                    user.Id);

                return Result<LoginResponse>.Forbidden(
                    ["Your account is locked. Please try again later."]);
            }

            if (result.IsNotAllowed)
            {
                _logger.LogWarning(
                    "Login failed: Email is not confirmed for user {UserId}.",
                    user.Id);

                return Result<LoginResponse>.UAuthorized(
                    ["Email is not confirmed."]);
            }

            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Login failed: Invalid password for user {UserId}.",
                    user.Id);

                return Result<LoginResponse>.UAuthorized(
                    ["Invalid email or password."]);
            }

            var token = await _tokenService.GenerateToken(user);

            var response = new LoginResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email!,
                UserName = user.UserName!,
                Token = token
            };

            _logger.LogInformation(
                "User logged in successfully with ID {UserId}.",
                user.Id);

            return Result<LoginResponse>.Success(response);
        }
    }
}
