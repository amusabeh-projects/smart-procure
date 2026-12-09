using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Processes;

// Business Process Template Engine (Phase 1 v1.2, Phase 2 spec 4.5).
// Request types and workflows are versioned. A published version is immutable: the domain refuses
// changes, and database triggers (tenant-rules.sql) refuse them too. Running requests stay on the
// version they started with; edits always happen on a new draft version.

public enum VersionStatus : byte
{
    Draft = 1,
    Published = 2,
    Retired = 3,
}

public enum WorkflowAppliesTo : byte
{
    Request = 1,
    PurchaseOrder = 2,
}

/// <summary>What happens when an approver returns a request for changes and it is resubmitted.</summary>
public enum ReturnBehavior : byte
{
    Restart = 1, // approved decision: start again from stage 1
    Resume = 2,  // continue at the stage that returned it
}

/// <summary>How the approvers inside one stage act. Stages themselves always run in order.</summary>
public enum StageMode : byte
{
    Sequential = 1,   // approvers one after another
    ParallelAll = 2,  // everyone at once, all must approve
    ParallelAny = 3,  // everyone at once, first approval wins
    ParallelNofM = 4, // everyone at once, N approvals needed
}

public enum ApproverRuleType : byte
{
    User = 1,
    Role = 2,
    RoleInRequesterBranch = 3,
    RoleInRequesterDepartment = 4,
    RequesterManager = 5,
    DepartmentHead = 6,
}

public enum CustomFieldOwnerType : byte
{
    RequestTypeVersion = 1,
    Product = 2,
    Supplier = 3,
    PurchaseOrder = 4,
}

public enum CustomFieldLevel : byte
{
    Header = 1,
    Line = 2,
}

public enum CustomFieldDataType : byte
{
    Text = 1,
    LongText = 2,
    Number = 3,
    Boolean = 4,
    Date = 5,
    Option = 6,
    MultiOption = 7,
}

public enum DocumentType : byte
{
    Request = 1,
    PurchaseOrder = 2,
    GoodsReceipt = 3,
}

public enum SequenceResetPolicy : byte
{
    Never = 1,
    Yearly = 2,
}

internal static class Json
{
    /// <summary>Returns the trimmed JSON, or throws a DomainException if it does not parse.</summary>
    public static string? Validate(string? json, string code)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var _ = JsonDocument.Parse(json);
            return json.Trim();
        }
        catch (JsonException)
        {
            throw new DomainException(code, "The value is not valid JSON.");
        }
    }
}

// ---------------------------------------------------------------- Workflows

public sealed class WorkflowDefinition : AggregateRoot, ISoftDeletable
{
    private WorkflowDefinition() { }

    public WorkflowDefinition(string code, TranslatedText name, WorkflowAppliesTo appliesTo)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        AppliesTo = appliesTo;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public WorkflowAppliesTo AppliesTo { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void Rename(TranslatedText name) => Name = name;
    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}

public sealed class WorkflowVersion : AggregateRoot
{
    private readonly List<WorkflowStage> _stages = [];

    private WorkflowVersion() { }

    public WorkflowVersion(Guid workflowDefinitionId, int versionNo)
    {
        if (versionNo < 1)
        {
            throw new DomainException("workflow.version-no", "Version numbers start at 1.");
        }
        WorkflowDefinitionId = workflowDefinitionId;
        VersionNo = versionNo;
        Status = VersionStatus.Draft;
        ReturnBehavior = ReturnBehavior.Restart;
    }

    public Guid WorkflowDefinitionId { get; private set; }
    public int VersionNo { get; private set; }
    public VersionStatus Status { get; private set; }
    public ReturnBehavior ReturnBehavior { get; private set; }
    public DateTime? PublishedAt { get; private set; }

    public IReadOnlyList<WorkflowStage> Stages => _stages.OrderBy(s => s.StageNo).ToList();

    public void SetReturnBehavior(ReturnBehavior behavior)
    {
        EnsureDraft();
        ReturnBehavior = behavior;
    }

    public WorkflowStage AddStage(TranslatedText name, StageMode mode, int? requiredApprovals = null, int? slaHours = null)
    {
        EnsureDraft();
        var stage = new WorkflowStage(Id, _stages.Count + 1, name, mode, requiredApprovals, slaHours);
        _stages.Add(stage);
        return stage;
    }

    public StageApproverRule AddApprover(int stageNo, ApproverRuleType type, Guid? userId = null, Guid? roleId = null)
    {
        EnsureDraft();
        return Stage(stageNo).AddApprover(type, userId, roleId);
    }

    /// <summary>Condition that decides whether the stage applies (JSON expression; null = always).</summary>
    public void SetCondition(int stageNo, string? expressionJson)
    {
        EnsureDraft();
        Stage(stageNo).SetCondition(expressionJson);
    }

    public void SetEscalation(int stageNo, int? slaHours, string? escalateToRuleJson)
    {
        EnsureDraft();
        Stage(stageNo).SetEscalation(slaHours, escalateToRuleJson);
    }

    /// <summary>
    /// Freezes this version. Save the draft (stages, approvers, conditions) first and publish in a
    /// separate SaveChanges: the database refuses stage rows written under a published version.
    /// </summary>
    public void Publish(DateTime at)
    {
        EnsureDraft();
        if (_stages.Count == 0)
        {
            throw new DomainException("workflow.no-stages", "A workflow needs at least one stage.");
        }
        var empty = _stages.FirstOrDefault(s => s.ApproverRules.Count == 0);
        if (empty is not null)
        {
            throw new DomainException("workflow.no-approvers", $"Stage {empty.StageNo} has no approvers.");
        }
        Status = VersionStatus.Published;
        PublishedAt = at;
    }

    public void Retire()
    {
        if (Status != VersionStatus.Published)
        {
            throw new DomainException("workflow.retire", "Only a published version can be retired.");
        }
        Status = VersionStatus.Retired;
    }

    private WorkflowStage Stage(int stageNo) =>
        _stages.FirstOrDefault(s => s.StageNo == stageNo)
        ?? throw new DomainException("workflow.stage-missing", $"Stage {stageNo} does not exist.");

    private void EnsureDraft()
    {
        if (Status != VersionStatus.Draft)
        {
            throw new DomainException("workflow.immutable", "A published workflow version cannot be changed. Create a new version.");
        }
    }
}

public sealed class WorkflowStage : AuditableTenantEntity
{
    private readonly List<StageApproverRule> _approverRules = [];

    private WorkflowStage() { }

    internal WorkflowStage(Guid workflowVersionId, int stageNo, TranslatedText name, StageMode mode, int? requiredApprovals, int? slaHours)
    {
        if (mode == StageMode.ParallelNofM && requiredApprovals is null or < 1)
        {
            throw new DomainException("stage.required-approvals", "An N-of-M stage needs the number of approvals (at least 1).");
        }
        if (mode != StageMode.ParallelNofM && requiredApprovals is not null)
        {
            throw new DomainException("stage.required-approvals", "Only N-of-M stages take a number of approvals.");
        }
        WorkflowVersionId = workflowVersionId;
        StageNo = stageNo;
        Name = name;
        Mode = mode;
        RequiredApprovals = requiredApprovals;
        SetEscalation(slaHours, null);
    }

    public Guid WorkflowVersionId { get; private set; }
    public int StageNo { get; private set; }
    public TranslatedText Name { get; private set; } = null!;
    public StageMode Mode { get; private set; }
    public int? RequiredApprovals { get; private set; }
    public int? SlaHours { get; private set; }
    public string? EscalateToRuleJson { get; private set; }
    public StageCondition? Condition { get; private set; }

    public IReadOnlyCollection<StageApproverRule> ApproverRules => _approverRules;

    internal StageApproverRule AddApprover(ApproverRuleType type, Guid? userId, Guid? roleId)
    {
        var rule = new StageApproverRule(Id, type, userId, roleId);
        _approverRules.Add(rule);
        return rule;
    }

    internal void SetCondition(string? expressionJson)
    {
        var json = Json.Validate(expressionJson, "stage.condition");
        if (json is null)
        {
            Condition = null;
        }
        else if (Condition is null)
        {
            Condition = new StageCondition(Id, json);
        }
        else
        {
            Condition.Change(json);
        }
    }

    internal void SetEscalation(int? slaHours, string? escalateToRuleJson)
    {
        if (slaHours is < 1)
        {
            throw new DomainException("stage.sla", "SLA hours must be at least 1.");
        }
        SlaHours = slaHours;
        EscalateToRuleJson = Json.Validate(escalateToRuleJson, "stage.escalation");
    }
}

public sealed class StageApproverRule : AuditableTenantEntity
{
    private StageApproverRule() { }

    internal StageApproverRule(Guid stageId, ApproverRuleType ruleType, Guid? userId, Guid? roleId)
    {
        var needsUser = ruleType == ApproverRuleType.User;
        var needsRole = ruleType is ApproverRuleType.Role or ApproverRuleType.RoleInRequesterBranch or ApproverRuleType.RoleInRequesterDepartment;
        if (needsUser != userId.HasValue || needsRole != roleId.HasValue)
        {
            throw new DomainException("approver.target",
                "User rules need a user; role rules need a role; manager and department-head rules need neither.");
        }
        StageId = stageId;
        RuleType = ruleType;
        UserId = userId;
        RoleId = roleId;
    }

    public Guid StageId { get; private set; }
    public ApproverRuleType RuleType { get; private set; }

    /// <summary>org.OrganizationUsers row, for RuleType.User.</summary>
    public Guid? UserId { get; private set; }

    /// <summary>org.Roles row, for the three role-based rule types.</summary>
    public Guid? RoleId { get; private set; }
}

/// <summary>
/// JSON expression deciding whether a stage applies, e.g.
/// {"all":[{"field":"totalBase","op":"gte","value":5000},{"field":"categoryCode","op":"in","value":["IT"]}]}.
/// Evaluated by the workflow engine in Phase 7; never compiled or executed as code.
/// </summary>
public sealed class StageCondition : AuditableTenantEntity
{
    private StageCondition() { }

    internal StageCondition(Guid stageId, string expressionJson)
    {
        StageId = stageId;
        ExpressionJson = expressionJson;
    }

    public Guid StageId { get; private set; }
    public string ExpressionJson { get; private set; } = null!;

    internal void Change(string expressionJson) => ExpressionJson = expressionJson;
}

// ---------------------------------------------------------------- Request types

/// <summary>What a request type does once approved. Stored as JSON on the version.</summary>
public sealed record RequestTypeBehavior(
    bool NeedsItems,
    bool NeedsSupplier,
    bool CreatesPurchaseOrder,
    bool CreatesStockIssue,
    bool ServiceOnly)
{
    public static RequestTypeBehavior Purchase { get; } = new(true, false, true, false, false);
    public static RequestTypeBehavior StockIssue { get; } = new(true, false, false, true, false);
    public static RequestTypeBehavior Service { get; } = new(false, true, true, false, true);

    public void Validate()
    {
        if ((CreatesPurchaseOrder || CreatesStockIssue) && !NeedsItems && !ServiceOnly)
        {
            throw new DomainException("request-type.behavior", "Creating a purchase order or stock issue needs item lines.");
        }
        if (ServiceOnly && CreatesStockIssue)
        {
            throw new DomainException("request-type.behavior", "A service-only request cannot issue stock.");
        }
    }
}

/// <summary>A configurable kind of request, e.g. "Kitchen supply request" or "IT equipment request".</summary>
public sealed class RequestType : AggregateRoot, ISoftDeletable
{
    private RequestType() { }

    public RequestType(string code, TranslatedText name, string? iconKey = null)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name;
        IconKey = iconKey;
        IsActive = true;
    }

    public string Code { get; private set; } = null!;
    public TranslatedText Name { get; private set; } = null!;
    public string? IconKey { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>The published version new requests start on.</summary>
    public Guid? CurrentVersionId { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void Rename(TranslatedText name, string? iconKey)
    {
        Name = name;
        IconKey = iconKey;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;

    public void UseVersion(RequestTypeVersion version)
    {
        if (version.RequestTypeId != Id)
        {
            throw new DomainException("request-type.version", "The version belongs to another request type.");
        }
        if (version.Status != VersionStatus.Published)
        {
            throw new DomainException("request-type.version", "Only a published version can be made current.");
        }
        CurrentVersionId = version.Id;
    }
}

public sealed class RequestTypeVersion : AggregateRoot
{
    private RequestTypeVersion() { }

    public RequestTypeVersion(Guid requestTypeId, int versionNo, RequestTypeBehavior behavior, Guid workflowVersionId, string numberingSequenceKey)
    {
        if (versionNo < 1)
        {
            throw new DomainException("request-type.version-no", "Version numbers start at 1.");
        }
        RequestTypeId = requestTypeId;
        VersionNo = versionNo;
        Status = VersionStatus.Draft;
        Configure(behavior, workflowVersionId, null, numberingSequenceKey);
    }

    public Guid RequestTypeId { get; private set; }
    public int VersionNo { get; private set; }
    public VersionStatus Status { get; private set; }
    public RequestTypeBehavior Behavior { get; private set; } = null!;
    public Guid WorkflowVersionId { get; private set; }
    public Guid? DocumentTemplateId { get; private set; }

    /// <summary>process.DocumentSequences key used to number requests of this type, e.g. "REQ-IT".</summary>
    public string NumberingSequenceKey { get; private set; } = null!;

    public DateTime? PublishedAt { get; private set; }

    public void Configure(RequestTypeBehavior behavior, Guid workflowVersionId, Guid? documentTemplateId, string numberingSequenceKey)
    {
        EnsureDraft();
        behavior.Validate();
        if (string.IsNullOrWhiteSpace(numberingSequenceKey))
        {
            throw new DomainException("request-type.numbering", "A numbering sequence key is required.");
        }
        Behavior = behavior;
        WorkflowVersionId = workflowVersionId;
        DocumentTemplateId = documentTemplateId;
        NumberingSequenceKey = numberingSequenceKey.Trim().ToUpperInvariant();
    }

    /// <summary>Publishes this version. Its workflow version must already be published.</summary>
    public void Publish(WorkflowVersion workflow, DateTime at)
    {
        EnsureDraft();
        if (workflow.Id != WorkflowVersionId)
        {
            throw new DomainException("request-type.workflow", "That is not this version's workflow.");
        }
        if (workflow.Status != VersionStatus.Published)
        {
            throw new DomainException("request-type.workflow", "Publish the workflow version first.");
        }
        Status = VersionStatus.Published;
        PublishedAt = at;
    }

    public void Retire()
    {
        if (Status != VersionStatus.Published)
        {
            throw new DomainException("request-type.retire", "Only a published version can be retired.");
        }
        Status = VersionStatus.Retired;
    }

    private void EnsureDraft()
    {
        if (Status != VersionStatus.Draft)
        {
            throw new DomainException("request-type.immutable", "A published request type version cannot be changed. Create a new version.");
        }
    }
}

/// <summary>A tenant-defined field on a request type version, product, supplier or purchase order.</summary>
public sealed class CustomFieldDefinition : AuditableTenantEntity
{
    private static readonly Regex CodePattern = new("^[A-Z][A-Z0-9_]{0,49}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private CustomFieldDefinition() { }

    public CustomFieldDefinition(
        CustomFieldOwnerType ownerType, Guid? ownerId, CustomFieldLevel level, string code,
        TranslatedText label, CustomFieldDataType dataType, bool isRequired, int sortOrder)
    {
        var normalized = code.Trim().ToUpperInvariant();
        if (!CodePattern.IsMatch(normalized))
        {
            throw new DomainException("custom-field.code", "Field codes start with a letter and use only A-Z, 0-9 and _ (max 50).");
        }
        if (ownerType == CustomFieldOwnerType.RequestTypeVersion && ownerId is null)
        {
            throw new DomainException("custom-field.owner", "Request type fields belong to a specific version.");
        }
        OwnerType = ownerType;
        OwnerId = ownerId;
        Level = level;
        Code = normalized;
        Label = label;
        DataType = dataType;
        IsRequired = isRequired;
        SortOrder = sortOrder;
    }

    public CustomFieldOwnerType OwnerType { get; private set; }

    /// <summary>The owning RequestTypeVersion; null for fields that apply to every product, supplier or PO.</summary>
    public Guid? OwnerId { get; private set; }

    public CustomFieldLevel Level { get; private set; }
    public string Code { get; private set; } = null!;
    public TranslatedText Label { get; private set; } = null!;
    public CustomFieldDataType DataType { get; private set; }

    /// <summary>For Option / MultiOption: [{"value":"A","label":{"en":"…","ar":"…"}}].</summary>
    public string? OptionsJson { get; private set; }

    /// <summary>Extra rules, e.g. {"min":0,"max":100} or {"maxLength":200}.</summary>
    public string? ValidationJson { get; private set; }

    public bool IsRequired { get; private set; }
    public bool IsFilterable { get; private set; }
    public int SortOrder { get; private set; }

    public void SetOptions(string? optionsJson)
    {
        if (DataType is not (CustomFieldDataType.Option or CustomFieldDataType.MultiOption) && optionsJson is not null)
        {
            throw new DomainException("custom-field.options", "Only option fields have options.");
        }
        OptionsJson = Json.Validate(optionsJson, "custom-field.options");
    }

    public void SetValidation(string? validationJson) => ValidationJson = Json.Validate(validationJson, "custom-field.validation");

    public void SetFilterable(bool isFilterable)
    {
        if (isFilterable && DataType is CustomFieldDataType.LongText or CustomFieldDataType.MultiOption)
        {
            throw new DomainException("custom-field.filterable", "Long text and multi-option fields cannot be filterable.");
        }
        IsFilterable = isFilterable;
    }
}

// ---------------------------------------------------------------- Documents and numbering

public sealed class DocumentTemplate : AuditableTenantEntity, ISoftDeletable
{
    private DocumentTemplate() { }

    public DocumentTemplate(DocumentType documentType, string code, string language, string body)
    {
        DocumentType = documentType;
        Code = code.Trim().ToUpperInvariant();
        Language = language.Trim().ToLowerInvariant();
        ChangeBody(body);
    }

    public DocumentType DocumentType { get; private set; }
    public string Code { get; private set; } = null!;
    public string Language { get; private set; } = null!;

    /// <summary>Liquid-style template rendered to HTML, then PDF (Phase 8).</summary>
    public string Body { get; private set; } = null!;

    /// <summary>One default per document type and language; the application clears the old default first.</summary>
    public bool IsDefault { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public void ChangeBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new DomainException("document-template.body", "Template body is required.");
        }
        Body = body;
    }

    public void MakeDefault() => IsDefault = true;
    public void ClearDefault() => IsDefault = false;
}

/// <summary>Standard sequence keys created for every tenant at provisioning.</summary>
public static class DocumentNumberKeys
{
    public const string Request = "REQ";
    public const string PurchaseOrder = "PO";
    public const string GoodsReceipt = "GRN";
    public const string StockTransfer = "TRF";
    public const string StockAdjustment = "ADJ";
    public const string StockCount = "CNT";
}

/// <summary>
/// Number series for one document type (and optionally one branch), e.g. PO-2026-00042.
/// Numbers are unique and never reused; gaps are allowed (Phase 1 decision). IDocumentNumberService
/// takes the next value with UPDLOCK in its own short transaction.
/// </summary>
public sealed class DocumentSequence : AuditableTenantEntity
{
    private static readonly Regex PadToken = new("\\{(0+)\\}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private DocumentSequence() { }

    public DocumentSequence(string sequenceKey, Guid? branchId, string prefix, string pattern, SequenceResetPolicy resetPolicy, int currentPeriod)
    {
        if (string.IsNullOrWhiteSpace(sequenceKey))
        {
            throw new DomainException("sequence.key", "Sequence key is required.");
        }
        if (!PadToken.IsMatch(pattern))
        {
            throw new DomainException("sequence.pattern", "The pattern needs a number token such as {00000}.");
        }
        SequenceKey = sequenceKey.Trim().ToUpperInvariant();
        BranchId = branchId;
        Prefix = prefix.Trim().ToUpperInvariant();
        Pattern = pattern;
        ResetPolicy = resetPolicy;
        CurrentPeriod = resetPolicy == SequenceResetPolicy.Never ? 0 : currentPeriod;
        NextValue = 1;
    }

    public string SequenceKey { get; private set; } = null!;
    public Guid? BranchId { get; private set; }
    public string Prefix { get; private set; } = null!;

    /// <summary>Tokens: {PREFIX}, {YYYY}, {YY}, {MM}, and {000…} for the zero-padded number.</summary>
    public string Pattern { get; private set; } = null!;

    public SequenceResetPolicy ResetPolicy { get; private set; }

    /// <summary>The year for Yearly sequences; 0 for Never.</summary>
    public int CurrentPeriod { get; private set; }

    public long NextValue { get; private set; }

    public static int PeriodFor(SequenceResetPolicy policy, DateOnly date) =>
        policy == SequenceResetPolicy.Yearly ? date.Year : 0;

    /// <summary>Formats a number taken from this sequence, e.g. Format(42, 2026-03-01) = "PO-2026-00042".</summary>
    public string Format(long value, DateOnly date) => FormatNumber(Prefix, Pattern, value, date);

    /// <summary>The same formatting for a prefix and pattern read straight from the database by the numbering service.</summary>
    public static string FormatNumber(string prefix, string pattern, long value, DateOnly date)
    {
        var text = new StringBuilder(pattern)
            .Replace("{PREFIX}", prefix)
            .Replace("{YYYY}", date.Year.ToString("0000", CultureInfo.InvariantCulture))
            .Replace("{YY}", (date.Year % 100).ToString("00", CultureInfo.InvariantCulture))
            .Replace("{MM}", date.Month.ToString("00", CultureInfo.InvariantCulture))
            .ToString();
        return PadToken.Replace(text, m => value.ToString(new string('0', m.Groups[1].Value.Length), CultureInfo.InvariantCulture));
    }
}
