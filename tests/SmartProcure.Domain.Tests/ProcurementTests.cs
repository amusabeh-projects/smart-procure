using SmartProcure.Domain.Common;
using SmartProcure.Domain.Procurement;

namespace SmartProcure.Domain.Tests;

public class RequestTests
{
    private static Request NewRequest() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "SAR", 1m);

    [Fact]
    public void Lines_convert_to_base_units_and_total_the_estimate()
    {
        var request = NewRequest();
        var cartons = request.AddLine(Guid.NewGuid(), "Water 500ml", Guid.NewGuid(), 2m, 24m, estimatedUnitPrice: 30m);
        request.AddLine(null, "Delivery", Guid.NewGuid(), 1m, 1m, estimatedUnitPrice: 15m);

        Assert.Equal(48m, cartons.BaseQty);
        Assert.Equal(75m, request.EstimatedTotal);
        Assert.Equal(new[] { 1, 2 }, request.Lines.Select(l => l.LineNo));
    }

    [Fact]
    public void Number_is_assigned_on_first_submit_and_kept_after_return()
    {
        var request = NewRequest();
        Assert.Throws<DomainException>(() => request.Submit("REQ-1", DateTime.UtcNow)); // no lines
        request.AddLine(null, "Toner", Guid.NewGuid(), 1m, 1m);

        request.Submit("REQ-1", DateTime.UtcNow);
        request.StartApproval();
        request.ReturnForChanges();
        Assert.True(request.IsEditable);

        request.AddLine(null, "Paper", Guid.NewGuid(), 5m, 1m);
        request.Submit("REQ-2", DateTime.UtcNow);
        Assert.Equal("REQ-1", request.Number);
    }

    [Fact]
    public void Locked_after_submit_and_fulfilment_drives_status()
    {
        var request = NewRequest();
        request.AddLine(null, "Toner", Guid.NewGuid(), 10m, 1m);
        request.Submit("REQ-1", DateTime.UtcNow);
        Assert.Throws<DomainException>(() => request.AddLine(null, "More", Guid.NewGuid(), 1m, 1m));

        request.StartApproval();
        request.Approve(DateTime.UtcNow);
        request.RecordFulfilment(1, 4m);
        Assert.Equal(RequestStatus.PartiallyFulfilled, request.Status);
        Assert.Throws<DomainException>(() => request.RecordFulfilment(1, 7m)); // more than outstanding
        Assert.Throws<DomainException>(() => request.Cancel());                // already partly fulfilled
        request.RecordFulfilment(1, 6m);
        Assert.Equal(RequestStatus.Fulfilled, request.Status);
    }

    [Fact]
    public void Status_changes_must_follow_the_lifecycle()
    {
        var request = NewRequest();
        Assert.Throws<DomainException>(() => request.Approve(DateTime.UtcNow));
        Assert.Throws<DomainException>(() => request.StartApproval());
        request.Cancel();
        Assert.Equal(RequestStatus.Cancelled, request.Status);
    }
}

public class ApprovalInstanceTests
{
    private static ApprovalInstance TwoStages() =>
        new(ApprovalSubjectType.Request, Guid.NewGuid(), Guid.NewGuid(), 1, [1, 2], DateTime.UtcNow);

    [Fact]
    public void Approving_every_stage_approves_the_instance()
    {
        var approval = TwoStages();
        var manager = Guid.NewGuid();
        approval.ActivateStage(1, DateTime.UtcNow, null);
        var task = approval.AssignTask(1, manager, null, DateTime.UtcNow);
        approval.RecordAction(1, manager, null, ApprovalActionType.Approve, null, DateTime.UtcNow);
        Assert.Equal(ApprovalTaskStatus.Done, task.Status);

        approval.ApproveStage(1, DateTime.UtcNow);
        Assert.Equal(ApprovalInstanceStatus.Running, approval.Status);

        approval.SkipStage(2, DateTime.UtcNow); // its condition did not apply: nothing left, so approved
        Assert.Equal(ApprovalInstanceStatus.Approved, approval.Status);
        Assert.Equal(StageInstanceStatus.Skipped, approval.Stages[1].Status);
        Assert.Throws<DomainException>(() => approval.ActivateStage(2, DateTime.UtcNow, null));
    }

    [Fact]
    public void Stages_activate_in_order_and_rejection_ends_the_instance()
    {
        var approval = TwoStages();
        Assert.Throws<DomainException>(() => approval.ActivateStage(2, DateTime.UtcNow, null));

        approval.ActivateStage(1, DateTime.UtcNow, null);
        var task = approval.AssignTask(1, Guid.NewGuid(), null, DateTime.UtcNow);
        Assert.Throws<DomainException>(() => approval.RecordAction(1, Guid.NewGuid(), null, ApprovalActionType.Reject, null, DateTime.UtcNow));

        approval.RejectStage(1, DateTime.UtcNow);
        Assert.Equal(ApprovalInstanceStatus.Rejected, approval.Status);
        Assert.Equal(ApprovalTaskStatus.Cancelled, task.Status);
        Assert.Throws<DomainException>(() => approval.Return(DateTime.UtcNow));
    }

    [Fact]
    public void Single_stage_approval_completes()
    {
        var approval = new ApprovalInstance(ApprovalSubjectType.PurchaseOrder, Guid.NewGuid(), Guid.NewGuid(), 1, [1], DateTime.UtcNow);
        approval.ActivateStage(1, DateTime.UtcNow, null);
        approval.ApproveStage(1, DateTime.UtcNow);
        Assert.Equal(ApprovalInstanceStatus.Approved, approval.Status);
        Assert.NotNull(approval.CompletedAt);
    }
}

public class PurchaseOrderTests
{
    private static PurchaseOrder NewOrder() => new(Guid.NewGuid(), Guid.NewGuid(), "SAR", 1m);

    [Fact]
    public void Totals_apply_discount_before_tax()
    {
        var order = NewOrder();
        // 10 x 100 = 1000 gross, 10% discount = 100, tax 15% on 900 = 135, line total 1035
        var line = order.AddLine(Guid.NewGuid(), null, "Chairs", Guid.NewGuid(), 10m, 1m, 100m, discountPercent: 10m, taxPercent: 15m);
        order.AddLine(null, null, "Assembly", Guid.NewGuid(), 1m, 1m, 50m);

        Assert.Equal(1035m, line.LineTotal);
        Assert.Equal(1050m, order.Subtotal);
        Assert.Equal(100m, order.DiscountTotal);
        Assert.Equal(135m, order.TaxTotal);
        Assert.Equal(1085m, order.Total);
    }

    [Fact]
    public void Base_currency_total_uses_the_exchange_rate()
    {
        var order = new PurchaseOrder(Guid.NewGuid(), Guid.NewGuid(), "USD", 3.75m);
        order.AddLine(null, null, "Licence", Guid.NewGuid(), 1m, 1m, 200m);
        Assert.Equal(750m, order.TotalBase);
    }

    [Fact]
    public void Receipts_and_cancelled_remainders_drive_status()
    {
        var order = NewOrder();
        order.AddLine(Guid.NewGuid(), null, "Cups", Guid.NewGuid(), 2m, 24m, 30m); // 48 base units
        order.Issue("PO-1", DateTime.UtcNow);

        order.RecordReceipt(1, 40m);
        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, order.Status);
        Assert.Throws<DomainException>(() => order.RecordReceipt(1, 9m)); // only 8 outstanding

        order.CancelLineRemainder(1);
        Assert.Equal(PurchaseOrderStatus.Received, order.Status);
        Assert.Throws<DomainException>(() => order.Cancel());
    }

    [Fact]
    public void Revision_reopens_an_issued_order_and_keeps_its_number()
    {
        var order = NewOrder();
        order.AddLine(null, null, "Paint", Guid.NewGuid(), 5m, 1m, 20m);
        Assert.Throws<DomainException>(() => order.Issue(" ", DateTime.UtcNow));
        order.Issue("PO-7", DateTime.UtcNow);
        Assert.Throws<DomainException>(() => order.AddLine(null, null, "More", Guid.NewGuid(), 1m, 1m, 1m));

        order.StartRevision("Supplier changed the price", Guid.NewGuid(), DateTime.UtcNow);
        Assert.Equal(PurchaseOrderStatus.Draft, order.Status);
        Assert.Equal(1, order.RevisionNo);
        order.RemoveLine(1);
        order.AddLine(null, null, "Paint", Guid.NewGuid(), 5m, 1m, 18m);
        order.Issue("PO-IGNORED", DateTime.UtcNow);

        Assert.Equal("PO-7", order.Number);
        Assert.Equal(0, Assert.Single(order.Revisions).RevisionNo);
    }
}
