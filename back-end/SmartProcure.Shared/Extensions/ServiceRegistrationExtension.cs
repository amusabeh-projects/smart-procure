using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SmartProcure.Shared.Extensions
{
    public static class ServiceRegistrationExtension
    {
        // NOTE: If the interface has more than one implementation please register it manually...
        public static IServiceCollection RegisterServicesByConvention(this IServiceCollection services, Assembly assembly)
        {
            var endsWith = "Service";

            var classes = assembly.ExportedTypes
                .Where(x => !x.IsInterface && !x.IsAbstract && x.Name.EndsWith(endsWith))
                .ToList();

            foreach (var @class in classes)
            {
                var @interface = @class.GetInterface($"I{@class.Name}");

                if (@interface == null)
                {
                    services.AddScoped(@class);
                    continue;
                }

                RegisterBasedOnImplementation(services, endsWith, classes, @class);
            }

            return services;
        }

        private static void RegisterBasedOnImplementation(IServiceCollection services, string endsWith, IEnumerable<Type> typeServices, Type typeService)
        {
            var interfaces = typeService.GetInterfaces();

            if (interfaces.Length <= 0)
                return;

            foreach (var @interface in interfaces)
            {
                if (!@interface.Name.EndsWith(endsWith))
                    continue;

                var numberOfConcreteTypes = typeServices.Count(t => t.GetInterfaces().Contains(@interface));

                // If Interface has more than one implementation add it manually
                if (numberOfConcreteTypes > 1)
                    continue;


                services.TryAddTransient(@interface, typeService);
            }
        }
    }
}
