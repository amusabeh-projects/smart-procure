using SmartProcure.Domain.Common;
using SmartProcure.Domain.Suppliers;

namespace SmartProcure.Domain.Tests;

public class SupplierTests
{
    [Fact]
    public void First_contact_becomes_primary_and_switching_keeps_exactly_one()
    {
        var supplier = new Supplier("acme", "ACME Foods", "sar");
        var first = supplier.AddContact("Sara", "SARA@ACME.COM", null, "Sales", isPrimary: false);
        var second = supplier.AddContact("Omar", null, "+966500000000", "Accounts", isPrimary: false);

        Assert.True(first.IsPrimary);
        Assert.Equal("sara@acme.com", first.Email);
        Assert.Equal("ACME", supplier.Code);
        Assert.Equal("SAR", supplier.CurrencyCode);

        supplier.MakePrimaryContact(second.Id);
        Assert.Single(supplier.Contacts, c => c.IsPrimary);
        Assert.True(second.IsPrimary);
    }

    [Fact]
    public void Only_active_suppliers_can_receive_orders()
    {
        var supplier = new Supplier("S1", "Supplier", "SAR");
        Assert.True(supplier.CanReceiveOrders);
        supplier.PutOnHold();
        Assert.False(supplier.CanReceiveOrders);
        supplier.Activate();
        Assert.True(supplier.CanReceiveOrders);
    }

    [Fact]
    public void Price_changes_append_history_and_ignore_repeats()
    {
        var item = new SupplierProduct(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, "SAR", DateTime.UtcNow);
        item.ChangePrice(10m, "SAR", DateTime.UtcNow, PriceSource.Manual, null);         // same price: ignored
        item.ChangePrice(11.25m, "SAR", DateTime.UtcNow, PriceSource.Quotation, Guid.NewGuid());

        Assert.Equal(2, item.PriceHistory.Count);
        Assert.Equal(new Money(11.25m, "SAR"), item.Price);
        Assert.Equal(PriceSource.Quotation, item.PriceHistory.Last().Source);
    }

    [Fact]
    public void Rejects_negative_price_and_reversed_validity()
    {
        var item = new SupplierProduct(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1m, "SAR", DateTime.UtcNow);
        Assert.Throws<DomainException>(() => item.ChangePrice(-1m, "SAR", DateTime.UtcNow, PriceSource.Manual, null));
        Assert.Throws<DomainException>(() => item.SetTerms(null, 5, 1m, new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1)));
        Assert.Single(item.PriceHistory);
    }

    [Theory]
    [InlineData(30, 2.0, null)]   // percent without days
    [InlineData(30, 2.0, 45)]     // discount window longer than the due days
    [InlineData(-1, null, null)]  // negative due days
    public void Payment_terms_validate_the_discount(int dueDays, double? percent, int? days)
    {
        Assert.Throws<DomainException>(() =>
        {
            var term = new PaymentTerm("NET30", TranslatedText.Of("en", "Net 30"), 30);
            term.SetTerms(dueDays, percent is null ? null : (decimal)percent, days);
        });
    }

    [Fact]
    public void Document_expiry_is_checked_against_a_date()
    {
        var supplier = new Supplier("S2", "Supplier", "SAR");
        var licence = supplier.AddDocument("trade-licence", Guid.NewGuid(), new DateOnly(2026, 6, 30));
        Assert.Equal("TRADE-LICENCE", licence.DocumentType);
        Assert.True(licence.IsExpiredOn(new DateOnly(2026, 7, 1)));
        Assert.False(licence.IsExpiredOn(new DateOnly(2026, 6, 30)));
    }
}
