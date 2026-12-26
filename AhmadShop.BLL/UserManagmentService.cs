
using AhmadShop.DAL.DTO.Requests;
using AhmadShop.DAL.DTO.Response;
using AhmadShop.DAL.Model;
using Microsoft.AspNetCore.Identity;

namespace AhmadShop.BLL
{
    public class UserManagmentService : IUserManagmentService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserManagmentService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<List<UserResponse>> GetAllUsersAsync()
        {
            var users = _userManager.Users.ToList();
            var userResponses = new List<UserResponse>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);

                userResponses.Add(new UserResponse
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    Role = roles.FirstOrDefault() ?? string.Empty,
                    IsBlocked = user.LockoutEnd.HasValue &&
                                user.LockoutEnd > DateTimeOffset.UtcNow,
                    EmailConfirmed = user.EmailConfirmed
                });
            }

            return userResponses;
        }

        public async Task<UserDetailsResponse?> GetUserDetailsAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return null;

            var roles = await _userManager.GetRolesAsync(user);

            return new UserDetailsResponse
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                City = user.City,
                Street = user.Street,
                Role = roles.FirstOrDefault() ?? string.Empty,
                IsBlocked = user.LockoutEnd.HasValue &&
                            user.LockoutEnd > DateTimeOffset.UtcNow,
                EmailConfirmed = user.EmailConfirmed,
                LockoutEnd = user.LockoutEnd,
                AccessFailedCount = user.AccessFailedCount
            };
        }

        public async Task ChangeRoleAsync(
            string userId,
            ChangeRoleRequest request)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                throw new KeyNotFoundException("User not found.");

            if (!await _roleManager.RoleExistsAsync(request.Role))
                throw new InvalidOperationException("Role does not exist.");

            var currentRoles = await _userManager.GetRolesAsync(user);

            if (currentRoles.Contains(request.Role))
                return;

            var removeResult = await _userManager.RemoveFromRolesAsync(
                user, currentRoles);

            CheckIdentityResult(removeResult);

            var addResult = await _userManager.AddToRoleAsync(
                user, request.Role);

            if (!addResult.Succeeded)
            {
                if (currentRoles.Any())
                    await _userManager.AddToRolesAsync(user, currentRoles);

                CheckIdentityResult(addResult);
            }
        }

        public async Task BlockUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                throw new KeyNotFoundException("User not found.");

            var lockoutResult = await _userManager.SetLockoutEnabledAsync(
                user, true);

            CheckIdentityResult(lockoutResult);

            var result = await _userManager.SetLockoutEndDateAsync(
                user,
                DateTimeOffset.UtcNow.AddYears(100));

            CheckIdentityResult(result);
        }

        public async Task UnblockUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                throw new KeyNotFoundException("User not found.");

            var lockoutResult = await _userManager.SetLockoutEndDateAsync(
                user, null);

            CheckIdentityResult(lockoutResult);

            var resetResult = await _userManager.ResetAccessFailedCountAsync(
                user);

            CheckIdentityResult(resetResult);
        }

        private static void CheckIdentityResult(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                var errors = string.Join(", ",
                    result.Errors.Select(e => e.Description));

                throw new InvalidOperationException(errors);
            }
        }
    }
}
