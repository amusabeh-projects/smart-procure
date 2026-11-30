using Microsoft.EntityFrameworkCore;
using SmartProcure.Domain.Common;

namespace SmartProcure.Persistence.Conventions;

/// <summary>Physical conventions from the Phase 2 design (section 1), shared by both contexts.</summary>
public static class SharedConventions
{
    public static void Apply(ModelConfigurationBuilder builder)
    {
        builder.Properties<DateTime>().HaveColumnType("datetime2(3)");
        builder.Properties<DateTime?>().HaveColumnType("datetime2(3)");

        // Quantities and general decimals; money columns override to (19,4), rates to (19,8).
        builder.Properties<decimal>().HavePrecision(18, 4);
        builder.Properties<decimal?>().HavePrecision(18, 4);

        // Names default to nvarchar(200). Codes, JSON and long text override per property.
        builder.Properties<string>().AreUnicode().HaveMaxLength(200);

        builder.Properties<TranslatedText>()
            .HaveConversion<TranslatedTextConverter, TranslatedTextComparer>()
            .HaveColumnType("nvarchar(max)");
    }
}
