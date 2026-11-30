namespace SmartProcure.Domain.Common;

/// <summary>
/// Name or label in several languages, stored as JSON: {"en":"Flour","ar":"دقيق"}.
/// Falls back to the organization's default language, then to any value present.
/// </summary>
public sealed class TranslatedText : IEquatable<TranslatedText>
{
    private readonly Dictionary<string, string> _values;

    public TranslatedText(IDictionary<string, string> values)
    {
        _values = values
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key.ToLowerInvariant(), kv => kv.Value.Trim(), StringComparer.Ordinal);

        if (_values.Count == 0)
        {
            throw new DomainException("translation.empty", "At least one language value is required.");
        }
    }

    public static TranslatedText Of(string language, string value) => new(new Dictionary<string, string> { [language] = value });

    public IReadOnlyDictionary<string, string> Values => _values;

    public string Get(string language, string fallbackLanguage = "en")
    {
        if (_values.TryGetValue(language.ToLowerInvariant(), out var value)) return value;
        if (_values.TryGetValue(fallbackLanguage.ToLowerInvariant(), out value)) return value;
        return _values.Values.First();
    }

    public bool Equals(TranslatedText? other) =>
        other is not null && _values.Count == other._values.Count &&
        _values.All(kv => other._values.TryGetValue(kv.Key, out var v) && v == kv.Value);

    public override bool Equals(object? obj) => Equals(obj as TranslatedText);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var kv in _values.OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            hash.Add(kv.Key);
            hash.Add(kv.Value);
        }
        return hash.ToHashCode();
    }
}
