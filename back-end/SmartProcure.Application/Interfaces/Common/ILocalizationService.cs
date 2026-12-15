namespace SmartProcure.Application.Interfaces.Common
{
    public interface ILocalizationService
    {
        /// <summary>"en-US" or "ar-SA", from the request's Accept-Language header.</summary>
        string CurrentLanguage { get; }
        bool IsArabic { get; }
        string GetLocalizedValue(string key);
        string GetLocalizedValue(string key, params object[] args);
    }
}
