using SmartProcure.Domain.Common;

namespace SmartProcure.Domain.Procurement;

// Procurement schema (Phase 2 spec 4.6). Requests and purchase orders follow the fixed core statuses
// (Phase 1 decision 8). Document numbers are assigned on submit / issue, never on draft creation (spec 5.1).

public enum RequestPriority : byte
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4,
}

public enum ApprovalSubjectType : byte
{
    Request = 1,
    PurchaseOrder = 2,
}

public enum ApprovalInstanceStatus : byte
{
    Running = 1,
    Approved = 2,
    Rejected = 3,
    Returned = 4,
    Cancelled = 5,
}

public enum StageInstanceStatus : byte
{
    Pending = 1,
    Active = 2,
    Skipped = 3,
    Approved = 4,
    Rejected = 5,
}

public enum ApprovalTaskStatus : byte
{
    Open = 1,
    Done = 2,
    Cancelled = 3,
}

public enum ApprovalActionType : byte
{
    Approve = 1,
    Reject = 2,
    Return = 3,
    Delegate = 4,
    Escalate = 5,
    Comment = 6,
}

internal static class Amounts
{
    public static decimal Round(decimal value) => decimal.Round(value, 4, MidpointRounding.ToEven);

    public static void EnsureRate(decimal exchangeRate)
    {
        if (exchangeRate <= 0)
        {
            throw new DomainException("money.rate", "Exchange rate must be greater than zero.");
        }
    }

    public static string Currency(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length != 3)
        {
            throw new DomainException("money.currency", "Currency must be a 3-letter ISO 4217 code.");
        }
        return code.Trim().ToUpperInvariant();
    }
}

// ---------------------------------------------------------------- Requests

public sealed class Request : AggregateRoot
{
    private readonly List<RequestLine> _lines = [];

    private Request() { }

    public Request(Guid requestTypeVersionId, Guid requesterId, Guid branchId, string currencyCode, decimal exchangeRate)
    {
        Amounts.EnsureRate(exchangeRate);
        RequestTypeVersionId = requestTypeVersionId;
        RequesterId = requesterId;
        BranchId = branchId;
        CurrencyCode = Amounts.Currency(currencyCode);
        ExchangeRate = exchangeRate;
        Priority = RequestPriority.Normal;
        Status = RequestStatus.Draft;
    }

    /// <summary>Assigned on first submit; null while the request is a draft.</summary>
    public string? Number { get; private set; }

    /// <summary>The published version this request runs on; it never changes after creation.</summary>
    public Guid RequestTypeVersionId { get; private set; }

    public Guid RequesterId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? CostCenterId { get; private set; }
    public RequestPriority Priority { get; private set; }
    public DateOnly? RequiredBy { get; private set; }
    public string? Justification { get; private set; }
    public RequestStatus Status { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public decimal ExchangeRate { get; private set; }
    public decimal EstimatedTotal { get; private set; }
    public decimal EstimatedTotalBase { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? CustomFieldsJson { get; private set; }

    public IReadOnlyList<RequestLine> Lines => _lines.OrderBy(l => l.LineNo).ToList();

    public bool IsEditable => Status is RequestStatus.Draft or RequestStatus.ReturnedForChanges;

    public void SetDetails(RequestPriority priority, DateOnly? requiredBy, string? justification, Guid? departmentId, Guid? costCenterId)
    {
        EnsureEditable();
        if (justification?.Length > 2000)
        {
            throw new DomainException("request.justification", "Justification is limited to 2000 characters.");
        }
        Priority = priority;
        RequiredBy = requiredBy;
        Justification = string.IsNullOrWhiteSpace(justification) ? null : justification.Trim();
        DepartmentId = departmentId;
        CostCenterId = costCenterId;
    }

    /// <summary>
    /// Adds a line. <paramref name="factorToBase"/> comes from the product's unit conversion
    /// (1 for free-text services); <paramref name="estimatedUnitPrice"/> is per entered unit.
    /// </summary>
    public RequestLine AddLine(Guid? productId, string description, Guid enteredUnitId, decimal enteredQty, decimal factorToBase,
        decimal? estimatedUnitPrice = null, Guid? preferredSupplierId = null)
    {
        EnsureEditable();
        var line = new RequestLine(Id, NextLineNo(), productId, description, enteredUnitId, enteredQty, factorToBase, estimatedUnitPrice, preferredSupplierId);
        _lines.Add(line);
        Recalculate();
        return line;
    }

    public void RemoveLine(int lineNo)
    {
        EnsureEditable();
        _lines.Remove(Line(lineNo));
        Recalculate();
    }

    /// <summary>Submits for approval. The number is assigned on the first submit and kept on resubmits.</summary>
    public void Submit(string number, DateTime at, bool requiresLines = true)
    {
        EnsureEditable();
        if (requiresLines && _lines.Count == 0)
        {
            throw new DomainException("request.no-lines", "Add at least one line before submitting.");
        }
        if (Number is null)
        {
            if (string.IsNullOrWhiteSpace(number))
            {
                throw new DomainException("request.number", "A document number is required to submit.");
            }
            Number = number.Trim();
        }
        Status = RequestStatus.Submitted;
        SubmittedAt = at;
        Raise(new BusinessEventOccurred("RequestSubmitted", nameof(Request), Id, at,
            new Dictionary<string, object?> { ["number"] = Number, ["estimatedTotal"] = EstimatedTotal }));
    }

    public void StartApproval() => Transition(RequestStatus.Submitted, RequestStatus.InApproval);

    public void Approve(DateTime at)
    {
        Transition(RequestStatus.InApproval, RequestStatus.Approved);
        ApprovedAt = at;
        Raise(new BusinessEventOccurred("RequestApproved", nameof(Request), Id, at,
            new Dictionary<string, object?> { ["number"] = Number }));
    }

    public void Reject() => Transition(RequestStatus.InApproval, RequestStatus.Rejected);

    public void ReturnForChanges() => Transition(RequestStatus.InApproval, RequestStatus.ReturnedForChanges);

    /// <summary>Records stock issued or goods received against a line, in base units.</summary>
    public void RecordFulfilment(int lineNo, decimal baseQty)
    {
        if (Status is not (RequestStatus.Approved or RequestStatus.PartiallyFulfilled))
        {
            throw new DomainException("request.fulfil", "Only approved requests can be fulfilled.");
        }
        Line(lineNo).Fulfil(baseQty);
        Status = _lines.All(l => l.IsFulfilled) ? RequestStatus.Fulfilled : RequestStatus.PartiallyFulfilled;
    }

    public void Close()
    {
        if (Status is not (RequestStatus.Approved or RequestStatus.PartiallyFulfilled or RequestStatus.Fulfilled))
        {
            throw new DomainException("request.close", "Only approved or fulfilled requests can be closed.");
        }
        Status = RequestStatus.Closed;
    }

    public void Cancel()
    {
        if (Status is RequestStatus.Rejected or RequestStatus.Closed or RequestStatus.Cancelled or RequestStatus.Fulfilled
            || _lines.Any(l => l.FulfilledBaseQty > 0))
        {
            throw new DomainException("request.cancel", "This request can no longer be cancelled.");
        }
        Status = RequestStatus.Cancelled;
    }

    private void Transition(RequestStatus from, RequestStatus to)
    {
        if (Status != from)
        {
            throw new DomainException("request.status", $"Expected status {from} but the request is {Status}.");
        }
        Status = to;
    }

    private void Recalculate()
    {
        EstimatedTotal = Amounts.Round(_lines.Sum(l => l.EstimatedLineTotal));
        EstimatedTotalBase = Amounts.Round(EstimatedTotal * ExchangeRate);
    }

    private int NextLineNo() => _lines.Count == 0 ? 1 : _lines.Max(l => l.LineNo) + 1;

    private RequestLine Line(int lineNo) =>
        _lines.FirstOrDefault(l => l.LineNo == lineNo)
        ?? throw new DomainException("request.line-missing", $"Line {lineNo} does not exist.");

    private void EnsureEditable()
    {
        if (!IsEditable)
        {
            throw new DomainException("request.locked", "Only draft or returned requests can be changed.");
        }
    }
}

public sealed class RequestLine : AuditableTenantEntity
{
    private RequestLine() { }

    internal RequestLine(Guid requestId, int lineNo, Guid? productId, string description, Guid enteredUnitId, decimal enteredQty,
        decimal factorToBase, decimal? estimatedUnitPrice, Guid? preferredSupplierId)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("request-line.description", "Each line needs a description.");
        }
        if (enteredQty <= 0)
        {
            throw new DomainException("request-line.qty", "Quantity must be greater than zero.");
        }
        if (estimatedUnitPrice < 0)
        {
            throw new DomainException("request-line.price", "Estimated price cannot be negative.");
        }
        RequestId = requestId;
        LineNo = lineNo;
        ProductId = productId;
        Description = description.Trim();
        EnteredUnitId = enteredUnitId;
        EnteredQty = decimal.Round(enteredQty, 4);
        BaseQty = Quantity.FromEntered(enteredQty, factorToBase).Value;
        EstimatedUnitPrice = estimatedUnitPrice;
        PreferredSupplierId = preferredSupplierId;
    }

    public Guid RequestId { get; private set; }
    public int LineNo { get; private set; }

    /// <summary>Null for free-text services that are not in the catalog.</summary>
    public Guid? ProductId { get; private set; }

    public string Description { get; private set; } = null!;
    public Guid EnteredUnitId { get; private set; }
    public decimal EnteredQty { get; private set; }
    public decimal BaseQty { get; private set; }

    /// <summary>Per entered unit, in the request currency.</summary>
    public decimal? EstimatedUnitPrice { get; private set; }

    public Guid? PreferredSupplierId { get; private set; }
    public decimal FulfilledBaseQty { get; private set; }
    public string? CustomFieldsJson { get; private set; }

    public decimal EstimatedLineTotal => Amounts.Round(EnteredQty * (EstimatedUnitPrice ?? 0m));
    public decimal OutstandingBaseQty => BaseQty - FulfilledBaseQty;
    public bool IsFulfilled => FulfilledBaseQty >= BaseQty;

    internal void Fulfil(decimal baseQty)
    {
        if (baseQty <= 0 || baseQty > OutstandingBaseQty)
        {
            throw new DomainException("request-line.fulfil", $"Line {LineNo}: fulfil between 0 and the outstanding {OutstandingBaseQty}.");
        }
        FulfilledBaseQty += baseQty;
    }
}

// ---------------------------------------------------------------- Approvals

/// <summary>
/// One run of a published workflow version over a request or purchase order. A return for changes
/// ends the instance; the resubmit starts a new one with Cycle + 1 (ReturnBehavior decides whether it
/// restarts at stage 1). The workflow engine (Phase 7) decides who approves; this aggregate keeps the state.
/// </summary>
public sealed class ApprovalInstance : AggregateRoot
{
    private readonly List<ApprovalStageInstance> _stages = [];

    private ApprovalInstance() { }

    public ApprovalInstance(ApprovalSubjectType subjectType, Guid subjectId, Guid workflowVersionId, int cycle,
        IReadOnlyCollection<int> stageNumbers, DateTime startedAt)
    {
        if (cycle < 1)
        {
            throw new DomainException("approval.cycle", "Cycles start at 1.");
        }
        if (stageNumbers.Count == 0)
        {
            throw new DomainException("approval.no-stages", "An approval needs at least one stage.");
        }
        SubjectType = subjectType;
        SubjectId = subjectId;
        WorkflowVersionId = workflowVersionId;
        Cycle = cycle;
        Status = ApprovalInstanceStatus.Running;
        StartedAt = startedAt;
        foreach (var stageNo in stageNumbers.Distinct().Order())
        {
            _stages.Add(new ApprovalStageInstance(Id, stageNo));
        }
    }

    public ApprovalSubjectType SubjectType { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid WorkflowVersionId { get; private set; }
    public ApprovalInstanceStatus Status { get; private set; }
    public int? CurrentStageNo { get; private set; }
    public int Cycle { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public IReadOnlyList<ApprovalStageInstance> Stages => _stages.OrderBy(s => s.StageNo).ToList();

    /// <summary>Activates a stage whose condition applied; stages before it must be finished.</summary>
    public ApprovalStageInstance ActivateStage(int stageNo, DateTime at, DateTime? dueAt)
    {
        EnsureRunning();
        if (_stages.Any(s => s.StageNo < stageNo && s.IsOpen))
        {
            throw new DomainException("approval.order", "Earlier stages must finish first.");
        }
        var stage = Stage(stageNo);
        stage.Activate(at, dueAt);
        CurrentStageNo = stageNo;
        return stage;
    }

    /// <summary>Marks a stage whose condition did not apply. Skipping the last open stage approves the instance.</summary>
    public void SkipStage(int stageNo, DateTime at)
    {
        EnsureRunning();
        Stage(stageNo).Skip();
        if (_stages.All(s => !s.IsOpen))
        {
            Finish(ApprovalInstanceStatus.Approved, at);
        }
    }

    public ApprovalTask AssignTask(int stageNo, Guid assigneeUserId, Guid? onBehalfOfUserId, DateTime at)
    {
        EnsureRunning();
        return Stage(stageNo).AssignTask(assigneeUserId, onBehalfOfUserId, at);
    }

    /// <summary>Appends an action to the stage's log. The engine then decides the stage outcome.</summary>
    public ApprovalAction RecordAction(int stageNo, Guid actorUserId, Guid? onBehalfOfUserId, ApprovalActionType action, string? comment, DateTime at)
    {
        EnsureRunning();
        return Stage(stageNo).RecordAction(actorUserId, onBehalfOfUserId, action, comment, at);
    }

    /// <summary>
    /// Closes a stage as approved. When no stage is left open the instance is approved
    /// and the caller approves the subject.
    /// </summary>
    public void ApproveStage(int stageNo, DateTime at)
    {
        EnsureRunning();
        Stage(stageNo).Complete(StageInstanceStatus.Approved, at);
        if (_stages.All(s => !s.IsOpen))
        {
            Finish(ApprovalInstanceStatus.Approved, at);
        }
    }

    public void RejectStage(int stageNo, DateTime at)
    {
        EnsureRunning();
        Stage(stageNo).Complete(StageInstanceStatus.Rejected, at);
        Finish(ApprovalInstanceStatus.Rejected, at);
    }

    public void Return(DateTime at)
    {
        EnsureRunning();
        Finish(ApprovalInstanceStatus.Returned, at);
    }

    public void Cancel(DateTime at)
    {
        EnsureRunning();
        Finish(ApprovalInstanceStatus.Cancelled, at);
    }

    private void Finish(ApprovalInstanceStatus status, DateTime at)
    {
        foreach (var stage in _stages) stage.CancelOpenTasks();
        Status = status;
        CompletedAt = at;
        CurrentStageNo = null;
    }

    private ApprovalStageInstance Stage(int stageNo) =>
        _stages.FirstOrDefault(s => s.StageNo == stageNo)
        ?? throw new DomainException("approval.stage-missing", $"Stage {stageNo} is not part of this approval.");

    private void EnsureRunning()
    {
        if (Status != ApprovalInstanceStatus.Running)
        {
            throw new DomainException("approval.finished", "This approval has already finished.");
        }
    }
}

public sealed class ApprovalStageInstance : AuditableTenantEntity
{
    private readonly List<ApprovalTask> _tasks = [];
    private readonly List<ApprovalAction> _actions = [];

    private ApprovalStageInstance() { }

    internal ApprovalStageInstance(Guid approvalInstanceId, int stageNo)
    {
        ApprovalInstanceId = approvalInstanceId;
        StageNo = stageNo;
        Status = StageInstanceStatus.Pending;
    }

    public Guid ApprovalInstanceId { get; private set; }
    public int StageNo { get; private set; }
    public StageInstanceStatus Status { get; private set; }
    public DateTime? ActivatedAt { get; private set; }

    /// <summary>SLA deadline; the escalation job looks for active stages past it.</summary>
    public DateTime? DueAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public IReadOnlyCollection<ApprovalTask> Tasks => _tasks;
    public IReadOnlyCollection<ApprovalAction> Actions => _actions;

    public bool IsOpen => Status is StageInstanceStatus.Pending or StageInstanceStatus.Active;

    internal void Activate(DateTime at, DateTime? dueAt)
    {
        if (Status != StageInstanceStatus.Pending)
        {
            throw new DomainException("approval-stage.activate", $"Stage {StageNo} is not pending.");
        }
        Status = StageInstanceStatus.Active;
        ActivatedAt = at;
        DueAt = dueAt;
    }

    internal void Skip()
    {
        if (Status != StageInstanceStatus.Pending)
        {
            throw new DomainException("approval-stage.skip", $"Stage {StageNo} is not pending.");
        }
        Status = StageInstanceStatus.Skipped;
    }

    internal ApprovalTask AssignTask(Guid assigneeUserId, Guid? onBehalfOfUserId, DateTime at)
    {
        EnsureActive();
        if (_tasks.Any(t => t.AssigneeUserId == assigneeUserId && t.Status == ApprovalTaskStatus.Open))
        {
            throw new DomainException("approval-task.duplicate", "This approver already has an open task for the stage.");
        }
        var task = new ApprovalTask(Id, assigneeUserId, onBehalfOfUserId, at);
        _tasks.Add(task);
        return task;
    }

    internal ApprovalAction RecordAction(Guid actorUserId, Guid? onBehalfOfUserId, ApprovalActionType action, string? comment, DateTime at)
    {
        EnsureActive();
        if (action is ApprovalActionType.Reject or ApprovalActionType.Return && string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("approval-action.comment", "Rejecting or returning needs a comment.");
        }
        var entry = new ApprovalAction(Id, actorUserId, onBehalfOfUserId, action, comment, at);
        _actions.Add(entry);

        if (action is ApprovalActionType.Approve or ApprovalActionType.Reject or ApprovalActionType.Return)
        {
            // The approver's own task (or the one they act for) is done.
            var owner = onBehalfOfUserId ?? actorUserId;
            foreach (var task in _tasks.Where(t => t.Status == ApprovalTaskStatus.Open
                         && (t.AssigneeUserId == actorUserId || t.AssigneeUserId == owner)))
            {
                task.Complete();
            }
        }
        return entry;
    }

    internal void Complete(StageInstanceStatus outcome, DateTime at)
    {
        EnsureActive();
        Status = outcome;
        CompletedAt = at;
        CancelOpenTasks();
    }

    internal void CancelOpenTasks()
    {
        foreach (var task in _tasks.Where(t => t.Status == ApprovalTaskStatus.Open)) task.Cancel();
    }

    private void EnsureActive()
    {
        if (Status != StageInstanceStatus.Active)
        {
            throw new DomainException("approval-stage.inactive", $"Stage {StageNo} is not active.");
        }
    }
}

/// <summary>An item in an approver's inbox.</summary>
public sealed class ApprovalTask : AuditableTenantEntity
{
    private ApprovalTask() { }

    internal ApprovalTask(Guid stageInstanceId, Guid assigneeUserId, Guid? onBehalfOfUserId, DateTime assignedAt)
    {
        StageInstanceId = stageInstanceId;
        AssigneeUserId = assigneeUserId;
        OnBehalfOfUserId = onBehalfOfUserId;
        AssignedAt = assignedAt;
        Status = ApprovalTaskStatus.Open;
    }

    public Guid StageInstanceId { get; private set; }
    public Guid AssigneeUserId { get; private set; }

    /// <summary>Set when the task was routed to a delegate; the original approver.</summary>
    public Guid? OnBehalfOfUserId { get; private set; }

    public ApprovalTaskStatus Status { get; private set; }
    public DateTime AssignedAt { get; private set; }

    internal void Complete() => Status = ApprovalTaskStatus.Done;
    internal void Cancel() => Status = ApprovalTaskStatus.Cancelled;
}

/// <summary>Append-only log of what each approver did (app_tenant is denied UPDATE/DELETE).</summary>
[NotAudited] // append-only approval history
public sealed class ApprovalAction : TenantEntity
{
    private ApprovalAction() { }

    internal ApprovalAction(Guid stageInstanceId, Guid actorUserId, Guid? onBehalfOfUserId, ApprovalActionType action, string? comment, DateTime actedAt)
    {
        if (comment?.Length > 2000)
        {
            throw new DomainException("approval-action.comment", "Comments are limited to 2000 characters.");
        }
        StageInstanceId = stageInstanceId;
        ActorUserId = actorUserId;
        OnBehalfOfUserId = onBehalfOfUserId;
        Action = action;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        ActedAt = actedAt;
    }

    public Guid StageInstanceId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public Guid? OnBehalfOfUserId { get; private set; }
    public ApprovalActionType Action { get; private set; }
    public string? Comment { get; private set; }
    public DateTime ActedAt { get; private set; }
}

// ---------------------------------------------------------------- Purchase orders

public sealed class PurchaseOrder : AggregateRoot
{
    private readonly List<PurchaseOrderLine> _lines = [];
    private readonly List<PurchaseOrderRevision> _revisions = [];

    private PurchaseOrder() { }

    public PurchaseOrder(Guid supplierId, Guid branchId, string currencyCode, decimal exchangeRate)
    {
        Amounts.EnsureRate(exchangeRate);
        SupplierId = supplierId;
        BranchId = branchId;
        CurrencyCode = Amounts.Currency(currencyCode);
        ExchangeRate = exchangeRate;
        Status = PurchaseOrderStatus.Draft;
    }

    /// <summary>Assigned on first issue; kept across revisions.</summary>
    public string? Number { get; private set; }

    public Guid SupplierId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid? DeliverToWarehouseId { get; private set; }
    public PurchaseOrderStatus Status { get; private set; }
    public int RevisionNo { get; private set; }
    public string CurrencyCode { get; private set; } = null!;
    public decimal ExchangeRate { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal Total { get; private set; }
    public decimal TotalBase { get; private set; }
    public Guid? PaymentTermId { get; private set; }
    public DateOnly? ExpectedDate { get; private set; }
    public DateTime? IssuedAt { get; private set; }
    public string? CustomFieldsJson { get; private set; }

    public IReadOnlyList<PurchaseOrderLine> Lines => _lines.OrderBy(l => l.LineNo).ToList();
    public IReadOnlyList<PurchaseOrderRevision> Revisions => _revisions.OrderBy(r => r.RevisionNo).ToList();

    public void SetDelivery(Guid? deliverToWarehouseId, DateOnly? expectedDate, Guid? paymentTermId)
    {
        EnsureDraft();
        DeliverToWarehouseId = deliverToWarehouseId;
        ExpectedDate = expectedDate;
        PaymentTermId = paymentTermId;
    }

    /// <summary>
    /// Adds a line. <paramref name="factorToBase"/> is copied from the product's conversion now, so a later
    /// change to the product's units never changes this order's quantities (spec 4.6).
    /// </summary>
    public PurchaseOrderLine AddLine(Guid? productId, Guid? requestLineId, string description, Guid purchaseUnitId,
        decimal orderedQty, decimal factorToBase, decimal unitPrice, decimal discountPercent = 0m, decimal taxPercent = 0m)
    {
        EnsureDraft();
        var lineNo = _lines.Count == 0 ? 1 : _lines.Max(l => l.LineNo) + 1;
        var line = new PurchaseOrderLine(Id, lineNo, productId, requestLineId, description, purchaseUnitId,
            orderedQty, factorToBase, unitPrice, discountPercent, taxPercent);
        _lines.Add(line);
        Recalculate();
        return line;
    }

    public void RemoveLine(int lineNo)
    {
        EnsureDraft();
        _lines.Remove(Line(lineNo));
        Recalculate();
    }

    public void SubmitForApproval()
    {
        EnsureDraft();
        EnsureHasLines();
        Status = PurchaseOrderStatus.PendingApproval;
    }

    /// <summary>Sends the order to the supplier. The number is assigned on the first issue only.</summary>
    public void Issue(string number, DateTime at)
    {
        if (Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.PendingApproval))
        {
            throw new DomainException("po.issue", "Only draft or approved orders can be issued.");
        }
        EnsureHasLines();
        if (Number is null)
        {
            if (string.IsNullOrWhiteSpace(number))
            {
                throw new DomainException("po.number", "A document number is required to issue.");
            }
            Number = number.Trim();
        }
        Status = PurchaseOrderStatus.Issued;
        IssuedAt = at;
        Raise(new BusinessEventOccurred("PoIssued", nameof(PurchaseOrder), Id, at,
            new Dictionary<string, object?> { ["number"] = Number, ["supplierId"] = SupplierId }));
    }

    public void Acknowledge()
    {
        if (Status != PurchaseOrderStatus.Issued)
        {
            throw new DomainException("po.acknowledge", "Only issued orders can be acknowledged.");
        }
        Status = PurchaseOrderStatus.Acknowledged;
    }

    /// <summary>
    /// Reopens an issued order for changes as a new revision. The caller snapshots the current order
    /// into common.DocumentSnapshots first and passes its id. Not allowed once goods were received.
    /// </summary>
    public PurchaseOrderRevision StartRevision(string reason, Guid snapshotId, DateTime at)
    {
        if (Status is not (PurchaseOrderStatus.Issued or PurchaseOrderStatus.Acknowledged))
        {
            throw new DomainException("po.revise", "Only issued orders can be revised.");
        }
        if (_lines.Any(l => l.ReceivedBaseQty > 0))
        {
            throw new DomainException("po.revise", "An order with received goods cannot be revised; cancel the remaining quantity instead.");
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("po.revise", "A reason is required for a revision.");
        }
        var revision = new PurchaseOrderRevision(Id, RevisionNo, reason.Trim(), snapshotId, at);
        _revisions.Add(revision);
        RevisionNo++;
        Status = PurchaseOrderStatus.Draft;
        return revision;
    }

    /// <summary>Records accepted goods against a line, in base units (called by goods receiving).</summary>
    public void RecordReceipt(int lineNo, decimal baseQty)
    {
        if (Status is not (PurchaseOrderStatus.Issued or PurchaseOrderStatus.Acknowledged or PurchaseOrderStatus.PartiallyReceived))
        {
            throw new DomainException("po.receive", "Goods can only be received on issued orders.");
        }
        Line(lineNo).Receive(baseQty);
        UpdateReceiptStatus();
    }

    /// <summary>Gives up on whatever is still outstanding on a line (supplier cannot deliver).</summary>
    public void CancelLineRemainder(int lineNo)
    {
        if (Status is not (PurchaseOrderStatus.Issued or PurchaseOrderStatus.Acknowledged or PurchaseOrderStatus.PartiallyReceived))
        {
            throw new DomainException("po.cancel-line", "Only open orders can have lines cancelled.");
        }
        Line(lineNo).CancelRemainder();
        UpdateReceiptStatus();
    }

    public void Cancel()
    {
        if (Status is PurchaseOrderStatus.Received or PurchaseOrderStatus.Closed or PurchaseOrderStatus.Cancelled
            || _lines.Any(l => l.ReceivedBaseQty > 0))
        {
            throw new DomainException("po.cancel", "This order can no longer be cancelled.");
        }
        Status = PurchaseOrderStatus.Cancelled;
    }

    public void Close()
    {
        if (Status is not (PurchaseOrderStatus.Received or PurchaseOrderStatus.PartiallyReceived))
        {
            throw new DomainException("po.close", "Only received or partially received orders can be closed.");
        }
        Status = PurchaseOrderStatus.Closed;
    }

    private void UpdateReceiptStatus()
    {
        var anyReceived = _lines.Any(l => l.ReceivedBaseQty > 0);
        if (_lines.All(l => l.OutstandingBaseQty == 0))
        {
            Status = anyReceived ? PurchaseOrderStatus.Received : PurchaseOrderStatus.Cancelled;
        }
        else if (anyReceived)
        {
            Status = PurchaseOrderStatus.PartiallyReceived;
        }
    }

    private void Recalculate()
    {
        Subtotal = Amounts.Round(_lines.Sum(l => l.GrossAmount));
        DiscountTotal = Amounts.Round(_lines.Sum(l => l.DiscountAmount));
        TaxTotal = Amounts.Round(_lines.Sum(l => l.TaxAmount));
        Total = Amounts.Round(Subtotal - DiscountTotal + TaxTotal);
        TotalBase = Amounts.Round(Total * ExchangeRate);
    }

    private PurchaseOrderLine Line(int lineNo) =>
        _lines.FirstOrDefault(l => l.LineNo == lineNo)
        ?? throw new DomainException("po.line-missing", $"Line {lineNo} does not exist.");

    private void EnsureHasLines()
    {
        if (_lines.Count == 0)
        {
            throw new DomainException("po.no-lines", "Add at least one line.");
        }
    }

    private void EnsureDraft()
    {
        if (Status != PurchaseOrderStatus.Draft)
        {
            throw new DomainException("po.locked", "Only draft orders can be changed. Start a revision to change an issued order.");
        }
    }
}

public sealed class PurchaseOrderLine : AuditableTenantEntity
{
    private PurchaseOrderLine() { }

    internal PurchaseOrderLine(Guid purchaseOrderId, int lineNo, Guid? productId, Guid? requestLineId, string description,
        Guid purchaseUnitId, decimal orderedQty, decimal factorToBase, decimal unitPrice, decimal discountPercent, decimal taxPercent)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("po-line.description", "Each line needs a description.");
        }
        if (orderedQty <= 0)
        {
            throw new DomainException("po-line.qty", "Ordered quantity must be greater than zero.");
        }
        if (unitPrice < 0)
        {
            throw new DomainException("po-line.price", "Unit price cannot be negative.");
        }
        if (discountPercent is < 0m or > 100m || taxPercent is < 0m or > 100m)
        {
            throw new DomainException("po-line.percent", "Discount and tax must be between 0 and 100%.");
        }
        PurchaseOrderId = purchaseOrderId;
        LineNo = lineNo;
        ProductId = productId;
        RequestLineId = requestLineId;
        Description = description.Trim();
        PurchaseUnitId = purchaseUnitId;
        OrderedQty = decimal.Round(orderedQty, 4);
        FactorToBase = factorToBase;
        OrderedBaseQty = Quantity.FromEntered(orderedQty, factorToBase).Value;
        UnitPrice = Amounts.Round(unitPrice);
        DiscountPercent = discountPercent;
        TaxPercent = taxPercent;
        LineTotal = Amounts.Round(GrossAmount - DiscountAmount + TaxAmount);
    }

    public Guid PurchaseOrderId { get; private set; }
    public int LineNo { get; private set; }
    public Guid? ProductId { get; private set; }

    /// <summary>The request line this order line fulfils (traceability: stock -> receipt -> PO -> request).</summary>
    public Guid? RequestLineId { get; private set; }

    public string Description { get; private set; } = null!;
    public Guid PurchaseUnitId { get; private set; }
    public decimal OrderedQty { get; private set; }
    public decimal FactorToBase { get; private set; }
    public decimal OrderedBaseQty { get; private set; }

    /// <summary>Per purchase unit, in the order currency.</summary>
    public decimal UnitPrice { get; private set; }

    public decimal DiscountPercent { get; private set; }
    public decimal TaxPercent { get; private set; }

    /// <summary>Net of discount, including tax.</summary>
    public decimal LineTotal { get; private set; }

    public decimal ReceivedBaseQty { get; private set; }
    public decimal CancelledBaseQty { get; private set; }

    public decimal GrossAmount => Amounts.Round(OrderedQty * UnitPrice);
    public decimal DiscountAmount => Amounts.Round(GrossAmount * DiscountPercent / 100m);
    public decimal TaxAmount => Amounts.Round((GrossAmount - DiscountAmount) * TaxPercent / 100m);
    public decimal OutstandingBaseQty => OrderedBaseQty - ReceivedBaseQty - CancelledBaseQty;

    internal void Receive(decimal baseQty)
    {
        if (baseQty <= 0 || baseQty > OutstandingBaseQty)
        {
            throw new DomainException("po-line.receive", $"Line {LineNo}: receive between 0 and the outstanding {OutstandingBaseQty}.");
        }
        ReceivedBaseQty += baseQty;
    }

    internal void CancelRemainder() => CancelledBaseQty += OutstandingBaseQty;
}

/// <summary>Record of one revision: which revision number it closed, why, and the snapshot of the order before the change.</summary>
public sealed class PurchaseOrderRevision : AuditableTenantEntity
{
    private PurchaseOrderRevision() { }

    internal PurchaseOrderRevision(Guid purchaseOrderId, int revisionNo, string reason, Guid snapshotId, DateTime revisedAt)
    {
        PurchaseOrderId = purchaseOrderId;
        RevisionNo = revisionNo;
        Reason = reason;
        SnapshotId = snapshotId;
        RevisedAt = revisedAt;
    }

    public Guid PurchaseOrderId { get; private set; }
    public int RevisionNo { get; private set; }
    public string Reason { get; private set; } = null!;

    /// <summary>common.DocumentSnapshots row (FK added with the common schema).</summary>
    public Guid SnapshotId { get; private set; }

    public DateTime RevisedAt { get; private set; }
}
