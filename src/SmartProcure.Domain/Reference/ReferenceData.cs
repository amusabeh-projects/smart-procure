using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Reference;

// ref schema (Phase 2 spec 4.1): small, static, global lists. Seeded by migrations (HasData), read by everyone,
// never tenant-owned. Keyed by their ISO codes.

/// <summary>ISO 4217.</summary>
public sealed class Currency
{
    private Currency() { }

    public Currency(string code, string name, byte minorUnits)
    {
        Code = code;
        Name = name;
        MinorUnits = minorUnits;
    }

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;

    /// <summary>Decimal places used for display and rounding of final amounts (SAR 2, KWD 3, JPY 0).</summary>
    public byte MinorUnits { get; private set; }
}

/// <summary>ISO 3166-1 alpha-2.</summary>
public sealed class Country
{
    private Country() { }

    public Country(string code, TranslatedText name, string defaultCurrencyCode)
    {
        Code = code;
        Name = name;
        DefaultCurrencyCode = defaultCurrencyCode;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public string DefaultCurrencyCode { get; private set; } = null!;
}

public sealed class Language
{
    private Language() { }

    public Language(string code, string name, bool isRtl)
    {
        Code = code;
        Name = name;
        IsRtl = isRtl;
    }

    public string Code { get; private set; } = null!;

    /// <summary>The language's own name ("English", "العربية").</summary>
    public string Name { get; private set; } = null!;

    public bool IsRtl { get; private set; }
}

/// <summary>Standard units copied into a new tenant's units at provisioning; tenants then add their own (carton, tray…).</summary>
public sealed class SystemUnit : Entity
{
    private SystemUnit() { }

    public SystemUnit(string code, TranslatedText name, UnitDimension dimension)
    {
        Code = code;
        Name = name;
        Dimension = dimension;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public UnitDimension Dimension { get; private set; }
}
