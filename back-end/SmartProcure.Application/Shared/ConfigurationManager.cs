using Microsoft.Extensions.Configuration;

namespace SmartProcure.Application.Shared
{
    public static class ConfigurationManager
    {
        private static IConfiguration _configuration;

        public static void Initialize(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public static string GetValue(string key)
        {
            return _configuration[key]!;
        }

        public static T GetValue<T>(string key)
        {
            var value = _configuration[key];

            return (T)Convert.ChangeType(value, typeof(T))!;
        }

        public static bool IsProduction()
        {
            return GetValue<bool>("isProduction");
        }
    }

}
