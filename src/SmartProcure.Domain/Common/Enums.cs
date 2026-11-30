namespace SmartProcure.Domain.Common;

// Fixed core statuses (Phase 1 decision 8). Stored as tinyint with CHECK constraints.
// Values are explicit and must never be renumbered once a migration has shipped.

public enum TenantState : byte
{
    Trial = 1,
    Active = 2,
    Grace = 3,
    ReadOnly = 4,
    Suspended = 5,
}

public enum DeploymentMode : byte
{
    Shared = 1,
    Dedicated = 2,
}

public enum RequestStatus : byte
{
    Draft = 1,
    Submitted = 2,
    InApproval = 3,
    ReturnedForChanges = 4,
    Approved = 5,
    Rejected = 6,
    PartiallyFulfilled = 7,
    Fulfilled = 8,
    Closed = 9,
    Cancelled = 10,
}

public enum PurchaseOrderStatus : byte
{
    Draft = 1,
    PendingApproval = 2,
    Issued = 3,
    Acknowledged = 4,
    PartiallyReceived = 5,
    Received = 6,
    Closed = 7,
    Cancelled = 8,
}

public enum ProductType : byte
{
    Stock = 1,
    NonStock = 2,
    Service = 3,
}

public enum UnitDimension : byte
{
    Count = 1,
    Mass = 2,
    Volume = 3,
    Length = 4,
    Time = 5,
}

public enum MemberStatus : byte
{
    Invited = 1,
    Active = 2,
    Disabled = 3,
}

public enum ScopeType : byte
{
    Organization = 1,
    Branch = 2,
    Department = 3,
    Warehouse = 4,
    Own = 5,
}

public enum AttributeDataType : byte
{
    Text = 1,
    Number = 2,
    Boolean = 3,
    Date = 4,
    Option = 5,
}
