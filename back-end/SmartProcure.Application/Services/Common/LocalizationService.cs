using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Shared;

namespace SmartProcure.Application.Services.Common
{
    public class LocalizationService : ILocalizationService
    {
        private const string DefaultLanguage = "en-US";
        private const string ArabicLanguage = "ar-SA";

        private readonly Dictionary<string, JObject> _localizations;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string LocalizationFilesPath = ConfigurationManager.GetValue("LocalizationFilesPath");

        public LocalizationService(IHttpContextAccessor httpContextAccessor)
        {
            _localizations = [];
            _httpContextAccessor = httpContextAccessor;

            if (string.IsNullOrEmpty(LocalizationFilesPath))
            {
                throw new ArgumentException("LocalizationFilesPath is not configured in appsettings.json");
            }
            var localizationDirectoryPath = Path.Combine(Directory.GetCurrentDirectory(), LocalizationFilesPath);

            foreach (var filePath in Directory.GetFiles(localizationDirectoryPath, "*.json"))
            {
                var langKey = Path.GetFileNameWithoutExtension(filePath);
                var fileContent = File.ReadAllText(filePath);
                var localizationData = JsonConvert.DeserializeObject<JObject>(fileContent);

                if (localizationData != null)
                {
                    _localizations[langKey] = localizationData;
                }
            }
        }

        public string CurrentLanguage
        {
            get
            {
                var header = _httpContextAccessor.HttpContext?.Request.Headers["Accept-Language"].ToString();
                return !string.IsNullOrEmpty(header) && header.StartsWith("ar", StringComparison.OrdinalIgnoreCase)
                    ? ArabicLanguage
                    : DefaultLanguage;
            }
        }

        public bool IsArabic => CurrentLanguage == ArabicLanguage;

        public string GetLocalizedValue(string key)
        {
            if (_localizations.TryGetValue(CurrentLanguage, out var translations) && translations.TryGetValue(key, out var value))
            {
                return value?.ToString() ?? key;
            }

            if (_localizations.TryGetValue(DefaultLanguage, out var fallback) && fallback.TryGetValue(key, out var fallbackValue))
            {
                return fallbackValue?.ToString() ?? key;
            }

            return key;
        }

        public string GetLocalizedValue(string key, params object[] args)
        {
            string messageTemplate = GetLocalizedValue(key);
            return string.Format(messageTemplate, args);
        }
    }
}
