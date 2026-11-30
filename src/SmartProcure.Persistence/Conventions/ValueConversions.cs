using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SmartProcure.Domain.Common;

namespace SmartProcure.Persistence.Conventions;

public sealed class TranslatedTextConverter() : ValueConverter<TranslatedText, string>(
    v => JsonSerializer.Serialize(v.Values, (JsonSerializerOptions?)null),
    v => new TranslatedText(JsonSerializer.Deserialize<Dictionary<string, string>>(v, (JsonSerializerOptions?)null)!));

public sealed class TranslatedTextComparer() : ValueComparer<TranslatedText>(
    (a, b) => a == null ? b == null : a.Equals(b),
    v => v.GetHashCode(),
    v => new TranslatedText(v.Values.ToDictionary(kv => kv.Key, kv => kv.Value)));

public static class ModelBuilderExtensions
{
    /// <summary>JSON column: nvarchar(max) + CHECK (ISJSON(col) = 1).</summary>
    public static PropertyBuilder<TProperty> IsJson<TProperty>(this PropertyBuilder<TProperty> property) =>
        property.HasColumnType("nvarchar(max)");

    public static void HasJsonCheck<T>(this EntityTypeBuilder<T> builder, string table, params string[] columns) where T : class
    {
        builder.ToTable(t =>
        {
            foreach (var column in columns)
            {
                t.HasCheckConstraint($"CK_{table}_{column}_IsJson", $"[{column}] IS NULL OR ISJSON([{column}]) = 1");
            }
        });
    }

    /// <summary>CHECK constraint listing an enum's defined values, so the database rejects unknown codes.</summary>
    public static void HasEnumCheck<T, TEnum>(this EntityTypeBuilder<T> builder, string table, string column)
        where T : class where TEnum : struct, Enum
    {
        var values = string.Join(", ", Enum.GetValues<TEnum>().Select(v => Convert.ToInt32(v, System.Globalization.CultureInfo.InvariantCulture)));
        builder.ToTable(t => t.HasCheckConstraint($"CK_{table}_{column}", $"[{column}] IN ({values})"));
    }
}
