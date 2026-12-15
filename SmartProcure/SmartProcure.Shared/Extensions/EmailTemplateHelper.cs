namespace SmartProcure.Shared.Extensions
{
    public static class EmailTemplateHelper
    {
        public static string ReplacePlaceholders(string template, Dictionary<string, string> values)
        {
            if (string.IsNullOrEmpty(template))
                return template;

            foreach (var item in values)
            {
                template = template.Replace($"{{{item.Key}}}", item.Value ?? string.Empty);
            }

            return template;
        }
    }
}
