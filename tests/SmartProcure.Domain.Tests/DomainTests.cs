using SmartProcure.Domain.Catalog;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.Organizations;

namespace SmartProcure.Domain.Tests;

public class MoneyTests
{
    [Fact]
    public void Adds_same_currency_and_rounds_to_four_places()
    {
        var total = new Money(10.12345m, "sar") + new Money(1m, "SAR");
        Assert.Equal(11.1234m, total.Amount);
        Assert.Equal("SAR", total.CurrencyCode);
    }

    [Fact]
    public void Refuses_to_mix_currencies()
    {
        var ex = Assert.Throws<DomainException>(() => new Money(1m, "SAR") + new Money(1m, "USD"));
        Assert.Equal("money.mismatch", ex.Code);
    }

    [Fact]
    public void Converts_to_base_currency_with_exchange_rate()
    {
        var baseAmount = new Money(100m, "USD").ToBase(3.75m, "SAR");
        Assert.Equal(new Money(375m, "SAR"), baseAmount);
    }
}

public class QuantityTests
{
    [Fact]
    public void Two_cartons_of_24_are_48_base_units()
    {
        Assert.Equal(48m, Quantity.FromEntered(2m, 24m).Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_non_positive_factor(decimal factor)
    {
        Assert.Throws<DomainException>(() => Quantity.FromEntered(1m, factor));
    }
}

public class SequentialGuidTests
{
    [Fact]
    public void Later_guids_sort_after_earlier_ones_in_sql_server_order()
    {
        var ids = Enumerable.Range(0, 200).Select(_ => SequentialGuid.NewGuid()).ToList();
        var sqlOrdered = ids.OrderBy(SqlServerSortKey, StringComparer.Ordinal).ToList();
        Assert.Equal(ids, sqlOrdered);
    }

    // SQL Server compares bytes 10-15 first, then 8-9, then 6-7, 4-5, 0-3.
    private static string SqlServerSortKey(Guid g)
    {
        var b = g.ToByteArray();
        int[] order = [10, 11, 12, 13, 14, 15, 8, 9, 6, 7, 4, 5, 0, 1, 2, 3];
        return Convert.ToHexString(order.Select(i => b[i]).ToArray());
    }
}

public class TranslatedTextTests
{
    [Fact]
    public void Falls_back_to_english_then_any_value()
    {
        var name = new TranslatedText(new Dictionary<string, string> { ["en"] = "Flour", ["ar"] = "دقيق" });
        Assert.Equal("دقيق", name.Get("ar"));
        Assert.Equal("Flour", name.Get("fr"));
        Assert.Equal("دقيق", TranslatedText.Of("ar", "دقيق").Get("en"));
    }

    [Fact]
    public void Requires_at_least_one_value()
    {
        Assert.Throws<DomainException>(() => new TranslatedText(new Dictionary<string, string> { ["en"] = " " }));
    }
}

public class ProductTests
{
    [Fact]
    public void Base_unit_always_has_factor_one_and_cartons_convert()
    {
        var bottle = Guid.NewGuid();
        var carton = Guid.NewGuid();
        var product = new Product("water-500", TranslatedText.Of("en", "Water 500ml"), Guid.NewGuid(), bottle, ProductType.Stock);

        product.SetConversion(carton, 24m, isPurchaseUnit: true, isIssueUnit: false);

        Assert.Equal(1m, product.FactorFor(bottle));
        Assert.Equal(24m, product.FactorFor(carton));
        Assert.Equal("WATER-500", product.Sku);
        Assert.Throws<DomainException>(() => product.SetConversion(bottle, 2m, true, true));
    }
}

public class OrganizationTests
{
    [Fact]
    public void Owner_role_cannot_lose_permissions()
    {
        var owner = new Role("owner", TranslatedText.Of("en", "Owner"), isSystem: true, isOwner: true);
        owner.Grant("Organization.Branch.Create");
        Assert.Throws<DomainException>(() => owner.Revoke("Organization.Branch.Create"));
    }

    [Theory]
    [InlineData(ScopeType.Branch, false)]
    [InlineData(ScopeType.Organization, true)]
    public void Scope_id_rules_are_enforced(ScopeType scope, bool withId)
    {
        Assert.Throws<DomainException>(() =>
            new UserRoleAssignment(Guid.NewGuid(), Guid.NewGuid(), scope, withId ? Guid.NewGuid() : null));
    }

    [Fact]
    public void Delegation_cannot_be_to_self()
    {
        var user = Guid.NewGuid();
        Assert.Throws<DomainException>(() =>
            new ApprovalDelegation(user, user, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), null, null));
    }
}
