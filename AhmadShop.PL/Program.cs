
using AhmadShop.BLL.Extensions;
using AhmadShop.BLL.Settings;
using AhmadShop.DAL.Data;
using AhmadShop.DAL.Extensions;
using AhmadShop.DAL.Model;
using AhmadShop.PL.Extensions;
using AhmadShop.PL.Handlers;
using AhmadShop.PL.Utils;
using Microsoft.AspNetCore.Identity;
using Serilog;

namespace AhmadShop.PL
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services
            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            // Data Access
            builder.Services.AddDataAccess(builder.Configuration);

            // Business Logic
            builder.Services.AddBusinessLogic();

            // Localization
            builder.Services.AddLocalizationConfiguration();

            // Http Context Accessor
            builder.Services.AddHttpContextAccessor();

            // Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // Authentication & Authorization
            builder.Services.AddAuthenticationServices(builder.Configuration);

            // Seeding
            builder.Services.AddSeeding();

            // Mapster
            MapsterConfig.RegisterMappings();

            // Exception Handling
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            // Serilog
            builder.Host.UseSerilog((context, configuration) =>
                configuration.ReadFrom.Configuration(context.Configuration));

            var app = builder.Build();

            app.UseSerilogRequestLogging();
            app.UseExceptionHandler();

            // Configure HTTP Pipeline
            app.UseRequestLocalization();

            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            // Serve uploaded images from wwwroot
            app.UseStaticFiles();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            // Run Seed Data
            using (var scope = app.Services.CreateScope())
            {
                var logger = scope.ServiceProvider
                    .GetRequiredService<ILogger<Program>>();

                try
                {
                    var seeders = scope.ServiceProvider
                        .GetServices<ISeedData>();

                    foreach (var seeder in seeders)
                    {
                        await seeder.DataSeed();
                    }

                    logger.LogInformation(
                        "Database seeding completed successfully.");
                }
                catch (Exception ex)
                {
                    logger.LogCritical(
                        ex,
                        "Database seeding failed. Application will stop.");

                    throw;
                }
            }

            await app.RunAsync();
        }
    }
}
