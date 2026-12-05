
using AhmadShop.DAL.Data;
using AhmadShop.DAL.Model;
using AhmadShop.DAL.Repositires;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AhmadShop.DAL.Extensions
{
    public static class DataAccessRegistration
    {
        public static IServiceCollection AddDataAccess(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Database
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DeafultConnection")));

            // Repositories
            services.AddScoped<IGenericRepositry<Category>,
                GenericRepository<Category>>();

            services.AddScoped<IGenericRepositry<Brand>,
                GenericRepository<Brand>>();

            services.AddScoped<IGenericRepositry<Product>,
                GenericRepository<Product>>();

            services.AddScoped<IUnitofwork, UnitOfWork>();

            return services;
        }
    }
}
