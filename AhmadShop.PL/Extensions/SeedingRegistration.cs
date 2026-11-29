
using AhmadShop.PL.Utils;
using Microsoft.Extensions.DependencyInjection;

namespace AhmadShop.PL.Extensions
{
    public static class SeedingRegistration
    {
        public static IServiceCollection AddSeeding(
            this IServiceCollection services)
        {
            services.AddScoped<ISeedData, RoleSeedData>();

            return services;
        }

        public static async Task UseSeeding(this WebApplication app)
        {
            using (var scope = app.Services.CreateScope())
            {
                var seeders = scope.ServiceProvider.GetServices<ISeedData>();

                foreach (var seeder in seeders)
                {
                    await seeder.DataSeed();
                }
            }
        }
    }
}
