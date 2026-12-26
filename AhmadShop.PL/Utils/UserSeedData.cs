
using AhmadShop.BLL.Common;
using AhmadShop.DAL.Model;
using Microsoft.AspNetCore.Identity;

namespace AhmadShop.PL.Utils
{
    public class UserSeedData : ISeedData
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;

        public UserSeedData(
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _configuration = configuration;
        }

        public async Task DataSeed()
        {
            await CreateUserAsync(
                "superadmin@ahmadshop.com",
                "Super Admin",
                "superadmin",
                _configuration["SeedUsers:SuperAdminPassword"]!,
                AppRoles.SuperAdmin);

            await CreateUserAsync(
                "admin@ahmadshop.com",
                "Admin",
                "admin",
                _configuration["SeedUsers:AdminPassword"]!,
                AppRoles.Admin);

            await CreateUserAsync(
                "user@ahmadshop.com",
                "User",
                "user",
                _configuration["SeedUsers:UserPassword"]!,
                AppRoles.User);
        }

        private async Task CreateUserAsync(
            string Email,
            string FullName,
            string UserName,
            string Password,
            string Role)
        {
            if (await _userManager.FindByEmailAsync(Email) is not null)
                return;

            if (string.IsNullOrWhiteSpace(Password))
                throw new InvalidOperationException(
                    $"Password is missing for [{Email}].");

            var user = new ApplicationUser
            {
                UserName = UserName,
                Email = Email,
                FullName = FullName,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, Password);

            if (!createResult.Succeeded)
                throw new InvalidOperationException(
                    $"Failed to Seed User [{Email}]: {GetErrors(createResult)}");

            var roleResult = await _userManager.AddToRoleAsync(user, Role);

            if (!roleResult.Succeeded)
                throw new InvalidOperationException(
                    $"Failed to Seed Role [{Role}] to [{Email}]: {GetErrors(roleResult)}");
        }

        private static string GetErrors(IdentityResult result)
        {
            return string.Join(", ", result.Errors.Select(e => e.Description));
        }
    }
}
