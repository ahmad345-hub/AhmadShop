using AhmadShop.BLL.Common;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.DTO.Response;
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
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

        public AuthService(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ITokenService tokenService,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _emailService = emailService;
            _configuration = configuration;
        }

        public async Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request)
        {
            if (request.Password != request.ConfirmPassword)
            {
                return Result<RegisterResponse>.Validation(
                    ["Password and Confirm Password do not match."]);
            }

            var existingEmail = await _userManager.FindByEmailAsync(request.Email);

            if (existingEmail != null)
            {
                return Result<RegisterResponse>.Conflict(
                    ["Email already exists."]);
            }

            var existingUserName = await _userManager.FindByNameAsync(request.UserName);

            if (existingUserName != null)
            {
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
                return Result<RegisterResponse>.Validation(
                    result.Errors.Select(e => e.Description).ToList());
            }

            var roleResult = await _userManager.AddToRoleAsync(user, "User");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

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

            return Result<RegisterResponse>.Success(response);
        }

        public async Task<Result<bool>> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
            {
                return Result<bool>.NotFound(["User not found."]);
            }

            var result = await _userManager.ConfirmEmailAsync(user, token);

            if (!result.Succeeded)
            {
                return Result<bool>.Validation(
                    result.Errors.Select(e => e.Description).ToList());
            }

            return Result<bool>.Success(true);
        }

        public async Task<Result<LoginResponse>> LoginAsync(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            if (user == null)
            {
                return Result<LoginResponse>.UAuthorized(
                    ["Invalid email or password."]);
            }

            var result = await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                return Result<LoginResponse>.Forbidden(
                    ["Your account is locked. Please try again later."]);
            }

            if (result.IsNotAllowed)
            {
                return Result<LoginResponse>.UAuthorized(
                    ["Email is not confirmed."]);
            }

            if (!result.Succeeded)
            {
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

            return Result<LoginResponse>.Success(response);
        }
    }
}