
using AhmadShop.BLL.Settings;
using Microsoft.AspNetCore.Localization;

namespace AhmadShop.PL.Extensions
{
    public static class AddLocalizationConfig
    {
        public static IServiceCollection AddLocalizationConfiguration(
            this IServiceCollection services)
        {
            services.Configure<RequestLocalizationOptions>(options =>
            {
                options.SetDefaultCulture(SupportedLanguage.Default);

                options.AddSupportedCultures(SupportedLanguage.Languages);
                options.AddSupportedUICultures(SupportedLanguage.Languages);

                options.RequestCultureProviders = new List<IRequestCultureProvider>
                {
                    new AcceptLanguageHeaderRequestCultureProvider()
                };
            });

            return services;
        }
    }
}
