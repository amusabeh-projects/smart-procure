namespace SmartProcure.Domain.Common;

/// <summary>A business rule was broken. Mapped to HTTP 422 by the API.</summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>Code tried to read or write another tenant's row. Always a bug; never shown to users in detail.</summary>
public sealed class TenantViolationException(string entityName)
    : Exception($"Cross-tenant write blocked for entity '{entityName}'.")
{
    public string EntityName { get; } = entityName;
}

/// <summary>Tenant-scoped code ran without a resolved tenant (for example a job message with no TenantId).</summary>
public sealed class TenantNotResolvedException()
    : Exception("No tenant is resolved for the current operation.");
