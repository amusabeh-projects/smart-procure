using SmartProcure.Domain.Common;
using SmartProcure.Domain.Inventory;
using SmartProcure.Domain.Procurement;
using SmartProcure.Domain.Shared;

namespace SmartProcure.Domain.Tests;

public class CommonEntityTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Attachments_are_scanned_once_and_downloadable_only_when_clean()
    {
        var attachment = new Attachment("Product", Guid.NewGuid(), @"C:\fakepath\photo.jpg", "image/jpeg", 100, new byte[32], "tenants/x/photo.jpg", null);
        Assert.Equal("photo.jpg", attachment.FileName);
        Assert.False(attachment.CanDownload);

        attachment.RecordScan(ScanStatus.Clean);
        Assert.True(attachment.CanDownload);
        Assert.Throws<DomainException>(() => attachment.RecordScan(ScanStatus.Infected));
    }

    [Theory]
    [InlineData(0L, 32, "tenants/x/a")]
    [InlineData(100L, 16, "tenants/x/a")]
    [InlineData(100L, 32, "other/x/a")]
    public void Attachments_need_a_size_a_hash_and_a_tenant_path(long size, int hashLength, string path) =>
        Assert.Throws<DomainException>(() => new Attachment("Product", Guid.NewGuid(), "a.pdf", "application/pdf", size, new byte[hashLength], path, null));

    [Fact]
    public void Exchange_rates_need_two_currencies_and_a_positive_rate()
    {
        Assert.Throws<DomainException>(() => new ExchangeRate("SAR", "SAR", 1m, DateOnly.FromDateTime(Now), ExchangeRateSource.Manual));
        Assert.Throws<DomainException>(() => new ExchangeRate("USD", "SAR", 0m, DateOnly.FromDateTime(Now), ExchangeRateSource.Manual));
        Assert.Throws<DomainException>(() => new ExchangeRate("usd", "SAR", 3.75m, DateOnly.FromDateTime(Now), ExchangeRateSource.Manual));
        Assert.Equal(3.75m, new ExchangeRate("USD", "SAR", 3.75m, DateOnly.FromDateTime(Now), ExchangeRateSource.Feed).Rate);
    }

    [Fact]
    public void Email_templates_need_a_subject() =>
        Assert.Throws<DomainException>(() => new NotificationTemplate("po.issued", NotificationChannel.Email, "en", null, "Body"));

    [Fact]
    public void Snapshots_detect_changed_content()
    {
        var snapshot = new DocumentSnapshot("PurchaseOrder", Guid.NewGuid(), 1, """{"total":10}""", Now);
        Assert.Equal(32, snapshot.ContentHash.Length);
        Assert.True(snapshot.IsIntact);
        Assert.Throws<DomainException>(() => new DocumentSnapshot("PurchaseOrder", Guid.NewGuid(), 0, "{}", Now));
    }

    [Fact]
    public void Notifications_keep_the_first_read_time()
    {
        var notification = new Notification(Guid.NewGuid(), "PoIssued", "po.issued.title", "{}", null, Now);
        notification.MarkRead(Now.AddMinutes(1));
        notification.MarkRead(Now.AddMinutes(5));
        Assert.Equal(Now.AddMinutes(1), notification.ReadAt);
    }
}

public class BusinessEventTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Issuing_a_po_raises_PoIssued_once()
    {
        var order = new PurchaseOrder(Guid.NewGuid(), Guid.NewGuid(), "SAR", 1m);
        order.AddLine(Guid.NewGuid(), null, "Cups", Guid.NewGuid(), 1m, 1m, 1m);
        order.Issue("PO-1", Now);

        var e = Assert.IsType<BusinessEventOccurred>(Assert.Single(order.DomainEvents));
        Assert.Equal("PoIssued", e.EventType);
        Assert.Equal(order.Id, e.SubjectId);
        Assert.Equal("PO-1", e.Data!["number"]);
    }

    [Fact]
    public void Posting_a_goods_receipt_raises_GoodsReceived()
    {
        var receipt = new GoodsReceipt(Guid.NewGuid(), Guid.NewGuid(), Now);
        receipt.AddLine(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, 1m, 1m, 0m, 0m);
        receipt.Post("GRN-1");
        Assert.Equal("GoodsReceived", Assert.IsType<BusinessEventOccurred>(Assert.Single(receipt.DomainEvents)).EventType);
    }

    [Fact]
    public void A_request_raises_submitted_then_approved()
    {
        var request = new Request(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "SAR", 1m);
        request.AddLine(null, "Cups", Guid.NewGuid(), 1m, 1m);
        request.Submit("REQ-1", Now);
        request.StartApproval();
        request.Approve(Now);
        Assert.Equal(new[] { "RequestSubmitted", "RequestApproved" },
            request.DomainEvents.Cast<BusinessEventOccurred>().Select(e => e.EventType));
    }
}
