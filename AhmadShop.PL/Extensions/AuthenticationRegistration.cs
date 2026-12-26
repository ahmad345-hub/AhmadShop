
using AhmadShop.BLL.Settings;
using AhmadShop.BLL.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using AhmadShop.PL.Authorization;
namespace AhmadShop.PL.Extensions
{
    public static class AuthenticationRegistration
    {
        public static IServiceCollection AddAuthenticationServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // JWT Authentication
            var jwtSettings = configuration.GetSection("Jwt");
            var secretKey = jwtSettings["SecretKey"];

            if (string.IsNullOrEmpty(secretKey))
            {
                throw new Exception("JWT SecretKey is missing from configuration.");
            }

            services.AddAuthentication(options =>
            {
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;

                options.DefaultAuthenticateScheme =
                    JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme =
                    JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    ValidIssuer = jwtSettings["Issuer"],
                    ValidAudience = jwtSettings["Audience"],

                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(secretKey)),

                    ClockSkew = TimeSpan.Zero
                };

                // JWT Error Diagnostics
                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        Console.WriteLine(
                            $"JWT Error: {context.Exception.Message}");

                        return Task.CompletedTask;
                    },

                    OnChallenge = context =>
                    {
                        Console.WriteLine(
                            $"JWT Challenge: {context.Error} - {context.ErrorDescription}");

                        return Task.CompletedTask;
                    }
                };
            });

            // Authorization Policies
            services.AddAuthorization(options =>
            {
                options.AddPolicy(AppPolicies.SuperAdminOnly, policy =>
                    policy.RequireRole(AppRoles.SuperAdmin));

                options.AddPolicy(AppPolicies.AdminOrSuperAdmin, policy =>
                    policy.RequireRole(AppRoles.Admin, AppRoles.SuperAdmin));

                options.AddPolicy(AppPolicies.AllRoles, policy =>
                    policy.RequireRole(
                        AppRoles.SuperAdmin,
                        AppRoles.Admin,
                        AppRoles.User));
            });

            return services;
        }
    }
}
