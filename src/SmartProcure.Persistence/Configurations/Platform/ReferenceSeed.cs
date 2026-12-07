using SmartProcure.Domain.Common;

namespace SmartProcure.Persistence.Configurations.Platform;

/// <summary>
/// Reference data seeded by migrations (HasData). Small curated ISO subsets for the launch markets;
/// add a row here and generate a platform migration to extend them. Ids of system units are fixed forever.
/// </summary>
internal static class ReferenceSeed
{
    public static readonly (string Code, string Name, byte MinorUnits)[] Currencies =
    [
        ("SAR", "Saudi Riyal", 2), ("AED", "UAE Dirham", 2), ("KWD", "Kuwaiti Dinar", 3), ("BHD", "Bahraini Dinar", 3),
        ("QAR", "Qatari Riyal", 2), ("OMR", "Omani Rial", 3), ("EGP", "Egyptian Pound", 2), ("JOD", "Jordanian Dinar", 3),
        ("USD", "US Dollar", 2), ("EUR", "Euro", 2), ("GBP", "Pound Sterling", 2), ("CNY", "Yuan Renminbi", 2),
        ("INR", "Indian Rupee", 2), ("PKR", "Pakistan Rupee", 2), ("TRY", "Turkish Lira", 2), ("JPY", "Yen", 0),
        ("CHF", "Swiss Franc", 2),
    ];

    public static readonly (string Code, string English, string Arabic, string Currency)[] Countries =
    [
        ("SA", "Saudi Arabia", "المملكة العربية السعودية", "SAR"), ("AE", "United Arab Emirates", "الإمارات العربية المتحدة", "AED"),
        ("KW", "Kuwait", "الكويت", "KWD"), ("BH", "Bahrain", "البحرين", "BHD"), ("QA", "Qatar", "قطر", "QAR"),
        ("OM", "Oman", "عُمان", "OMR"), ("EG", "Egypt", "مصر", "EGP"), ("JO", "Jordan", "الأردن", "JOD"),
        ("US", "United States", "الولايات المتحدة", "USD"), ("GB", "United Kingdom", "المملكة المتحدة", "GBP"),
        ("DE", "Germany", "ألمانيا", "EUR"), ("FR", "France", "فرنسا", "EUR"), ("CN", "China", "الصين", "CNY"),
        ("IN", "India", "الهند", "INR"), ("PK", "Pakistan", "باكستان", "PKR"), ("TR", "Türkiye", "تركيا", "TRY"),
    ];

    public static readonly (string Code, string Name, bool IsRtl)[] Languages =
    [
        ("en", "English", false), ("ar", "العربية", true),
    ];

    public static readonly (Guid Id, string Code, string English, string Arabic, UnitDimension Dimension)[] SystemUnits =
    [
        (new("0d6f4a10-0001-4c00-9000-000000000001"), "PCS", "Piece", "قطعة", UnitDimension.Count),
        (new("0d6f4a10-0002-4c00-9000-000000000002"), "KG", "Kilogram", "كيلوغرام", UnitDimension.Mass),
        (new("0d6f4a10-0003-4c00-9000-000000000003"), "G", "Gram", "غرام", UnitDimension.Mass),
        (new("0d6f4a10-0004-4c00-9000-000000000004"), "L", "Litre", "لتر", UnitDimension.Volume),
        (new("0d6f4a10-0005-4c00-9000-000000000005"), "ML", "Millilitre", "مليلتر", UnitDimension.Volume),
        (new("0d6f4a10-0006-4c00-9000-000000000006"), "M", "Metre", "متر", UnitDimension.Length),
        (new("0d6f4a10-0007-4c00-9000-000000000007"), "CM", "Centimetre", "سنتيمتر", UnitDimension.Length),
        (new("0d6f4a10-0008-4c00-9000-000000000008"), "H", "Hour", "ساعة", UnitDimension.Time),
    ];

    public static TranslatedText Name(string english, string arabic) =>
        new(new Dictionary<string, string> { ["en"] = english, ["ar"] = arabic });
}
