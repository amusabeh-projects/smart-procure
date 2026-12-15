using Mapster;
using Microsoft.Extensions.DependencyInjection;
using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Mapping;
using SmartProcure.Application.Services.Common;
using SmartProcure.Application.Services.Security;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Extensions;
using System.Reflection;
using SmartProcure.Application.Interfaces.Email;
using SmartProcure.Application.Services.Email;

namespace SmartProcure.Application
{
    public static class ApplicationDependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            var config = TypeAdapterConfig.GlobalSettings;
            config.Scan(Assembly.GetExecutingAssembly());
            SystemMappingProfile.RegisterMappings(config);
            services.RegisterServicesByConvention(Assembly.GetExecutingAssembly());
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<ILocalizationService, LocalizationService>();
            services.AddScoped<IEmailService, EmailService>();

            return services;
        }
    }
}
