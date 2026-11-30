namespace SmartProcure.Persistence;

/// <summary>Names of the EF Core 10 named query filters, so each can be ignored independently.</summary>
public static class QueryFilters
{
    public const string Tenant = "Tenant";
    public const string SoftDelete = "SoftDelete";
}

public static class Schemas
{
    public const string Platform = "platform";
    public const string Identity = "identity";
    public const string Ref = "ref";
    public const string Org = "org";
    public const string Catalog = "catalog";
    public const string Supplier = "supplier";
    public const string Process = "process";
    public const string Procurement = "procurement";
    public const string Inventory = "inventory";
    public const string Common = "common";
    public const string Security = "security";
}
