using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Organizations;

/// <summary>The tenant's company profile. Exactly one per tenant.</summary>
public sealed class Organization : AggregateRoot
{
    private Organization() { }

    public Organization(TranslatedText name, string countryCode, string baseCurrencyCode)
    {
        Name = name;
        CountryCode = countryCode.ToUpperInvariant();
        BaseCurrencyCode = baseCurrencyCode.ToUpperInvariant();
    }

    public TranslatedText Name { get; private set; } = null!;
    public string? LegalName { get; private set; }
    public string? TaxNumber { get; private set; }
    public string CountryCode { get; private set; } = null!;
    public string BaseCurrencyCode { get; private set; } = null!;
    public Guid? LogoAttachmentId { get; private set; }

    /// <summary>Allowed only until the first document is saved (the caller checks).</summary>
    public void ChangeBaseCurrency(string currencyCode) => BaseCurrencyCode = currencyCode.Trim().ToUpperInvariant();

    public void UpdateProfile(TranslatedText name, string? legalName, string? taxNumber)
    {
        Name = name;
        LegalName = legalName;
        TaxNumber = taxNumber;
    }
}

public sealed class OrganizationSetting : AuditableTenantEntity
{
    private OrganizationSetting() { }

    public OrganizationSetting(string key, string valueJson)
    {
        Key = key;
        ValueJson = valueJson;
    }

    public string Key { get; private set; } = null!;
    public string ValueJson { get; private set; } = null!;

    public void Set(string valueJson) => ValueJson = valueJson;
}

public sealed class TenantModule : AuditableTenantEntity
{
    private TenantModule() { }

    public TenantModule(string moduleCode, bool isEnabled)
    {
        ModuleCode = moduleCode;
        IsEnabled = isEnabled;
        EnabledAt = isEnabled ? DateTime.UtcNow : null;
    }

    public string ModuleCode { get; private set; } = null!;
    public bool IsEnabled { get; private set; }
    public DateTime? EnabledAt { get; private set; }

    public void Enable()
    {
        IsEnabled = true;
        EnabledAt = DateTime.UtcNow;
    }

    public void Disable() => IsEnabled = false;
}

public sealed class Branch : AggregateRoot, ISoftDeletable
{
    private Branch() { }

    public Branch(string code, TranslatedText name)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public string? AddressJson { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void Rename(TranslatedText name) => Name = name;
    public void Deactivate() => IsActive = false;
}

public sealed class Department : AggregateRoot, ISoftDeletable
{
    private Department() { }

    public Department(string code, TranslatedText name, Guid? parentDepartmentId, Guid? branchId)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        ParentDepartmentId = parentDepartmentId;
        BranchId = branchId;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public Guid? ParentDepartmentId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? HeadUserId { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void AssignHead(Guid organizationUserId) => HeadUserId = organizationUserId;
}

public sealed class CostCenter : AuditableTenantEntity
{
    private CostCenter() { }

    public CostCenter(string code, TranslatedText name)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public bool IsActive { get; private set; }
}

public sealed class Warehouse : AggregateRoot, ISoftDeletable
{
    private Warehouse() { }

    public Warehouse(string code, TranslatedText name, Guid branchId)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        BranchId = branchId;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public Guid BranchId { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void Rename(TranslatedText name) => Name = name;
}

public sealed class WarehouseLocation : AuditableTenantEntity
{
    private WarehouseLocation() { }

    public WarehouseLocation(Guid warehouseId, string code, string? description)
    {
        WarehouseId = warehouseId;
        Code = code.Trim().ToUpperInvariant();
        Description = description;
    }

    public Guid WarehouseId { get; private set; }
    public string Code { get; private set; } = null!;
    public string? Description { get; private set; }
}

/// <summary>A person's membership in this tenant. Roles and data scopes hang off this, not off the login.</summary>
public sealed class OrganizationUser : AggregateRoot
{
    private OrganizationUser() { }

    public OrganizationUser(Guid userAccountId, string displayName)
    {
        UserAccountId = userAccountId;
        DisplayName = displayName.Trim();
        Status = MemberStatus.Invited;
        PermissionsVersion = 1;
    }

    public Guid UserAccountId { get; private set; }
    public string DisplayName { get; private set; } = null!;
    public string? JobTitle { get; private set; }
    public Guid? DefaultBranchId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? ManagerId { get; private set; }
    public MemberStatus Status { get; private set; }

    /// <summary>When the person accepted (or, for the founding owner, signed up). Null while only invited.</summary>
    public DateTime? JoinedAt { get; private set; }

    /// <summary>Bumped on any role change; tokens carrying an older value are refreshed.</summary>
    public int PermissionsVersion { get; private set; }

    public void Activate() => Status = MemberStatus.Active;

    /// <summary>The person accepted the invitation (or founded the organization).</summary>
    public void Join(DateTime at)
    {
        Status = MemberStatus.Active;
        JoinedAt ??= at;
    }

    /// <summary>Back to Invited (an enabled member who never accepted, or a resent invitation after a revoke).</summary>
    public void Reinvite() => Status = MemberStatus.Invited;
    public void Disable() => Status = MemberStatus.Disabled;
    public void PermissionsChanged() => PermissionsVersion++;

    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 200)
        {
            throw new DomainException("member.name", "The name is required (200 characters at most).");
        }
        DisplayName = displayName.Trim();
    }

    public void Place(Guid? defaultBranchId, Guid? departmentId, Guid? managerId)
    {
        if (managerId == Id)
        {
            throw new DomainException("member.self-manager", "A member cannot be their own manager.");
        }
        DefaultBranchId = defaultBranchId;
        DepartmentId = departmentId;
        ManagerId = managerId;
    }
}

public sealed class Role : AggregateRoot, ISoftDeletable
{
    private readonly List<RolePermission> _permissions = [];

    private Role() { }

    public Role(string code, TranslatedText name, bool isSystem, bool isOwner = false)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        IsSystem = isSystem;
        IsOwner = isOwner;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public bool IsSystem { get; private set; }
    public bool IsOwner { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public IReadOnlyCollection<RolePermission> Permissions => _permissions;

    public void Grant(string permissionCode)
    {
        if (_permissions.Any(p => p.PermissionCode == permissionCode)) return;
        _permissions.Add(new RolePermission(Id, permissionCode));
    }

    public void Revoke(string permissionCode)
    {
        if (IsOwner)
        {
            throw new DomainException("role.owner-locked", "The Owner role cannot lose permissions.");
        }
        _permissions.RemoveAll(p => p.PermissionCode == permissionCode);
    }
}

public sealed class RolePermission : TenantEntity
{
    private RolePermission() { }

    internal RolePermission(Guid roleId, string permissionCode)
    {
        RoleId = roleId;
        PermissionCode = permissionCode;
    }

    public Guid RoleId { get; private set; }
    public string PermissionCode { get; private set; } = null!;
}

public sealed class UserRoleAssignment : AuditableTenantEntity
{
    private UserRoleAssignment() { }

    public UserRoleAssignment(Guid organizationUserId, Guid roleId, ScopeType scopeType, Guid? scopeId)
    {
        var needsId = scopeType is ScopeType.Branch or ScopeType.Department or ScopeType.Warehouse;
        if (needsId != scopeId.HasValue)
        {
            throw new DomainException("assignment.scope", "Branch, Department and Warehouse scopes need a ScopeId; others must not have one.");
        }
        OrganizationUserId = organizationUserId;
        RoleId = roleId;
        ScopeType = scopeType;
        ScopeId = scopeId;
    }

    public Guid OrganizationUserId { get; private set; }
    public Guid RoleId { get; private set; }
    public ScopeType ScopeType { get; private set; }
    public Guid? ScopeId { get; private set; }
}

public sealed class ApprovalDelegation : AuditableTenantEntity
{
    private ApprovalDelegation() { }

    public ApprovalDelegation(Guid fromUserId, Guid toUserId, DateTime startsAt, DateTime endsAt, Guid? requestTypeId, string? reason)
    {
        if (fromUserId == toUserId)
        {
            throw new DomainException("delegation.self", "A user cannot delegate to themselves.");
        }
        if (endsAt <= startsAt)
        {
            throw new DomainException("delegation.period", "The delegation must end after it starts.");
        }
        FromUserId = fromUserId;
        ToUserId = toUserId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        RequestTypeId = requestTypeId;
        Reason = reason;
    }

    public Guid FromUserId { get; private set; }
    public Guid ToUserId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public Guid? RequestTypeId { get; private set; }
    public string? Reason { get; private set; }
}
