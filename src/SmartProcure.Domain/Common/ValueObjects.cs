namespace SmartProcure.Domain.Common;

/// <summary>An amount in one currency. Stored as decimal(19,4) + char(3).</summary>
public readonly record struct Money
{
    public decimal Amount { get; }
    public string CurrencyCode { get; }

    public Money(decimal amount, string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Length != 3)
        {
            throw new DomainException("money.currency", "Currency must be a 3-letter ISO 4217 code.");
        }
        Amount = decimal.Round(amount, 4, MidpointRounding.ToEven);
        CurrencyCode = currencyCode.ToUpperInvariant();
    }

    public static Money Zero(string currencyCode) => new(0m, currencyCode);

    public Money ToBase(decimal exchangeRate, string baseCurrencyCode) =>
        new(Amount * exchangeRate, baseCurrencyCode);

    public static Money operator +(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return new Money(a.Amount + b.Amount, a.CurrencyCode);
    }

    public static Money operator -(Money a, Money b)
    {
        EnsureSameCurrency(a, b);
        return new Money(a.Amount - b.Amount, a.CurrencyCode);
    }

    public static Money operator *(Money a, decimal factor) => new(a.Amount * factor, a.CurrencyCode);

    private static void EnsureSameCurrency(Money a, Money b)
    {
        if (a.CurrencyCode != b.CurrencyCode)
        {
            throw new DomainException("money.mismatch", $"Cannot combine {a.CurrencyCode} and {b.CurrencyCode}.");
        }
    }

    public override string ToString() => $"{Amount:0.####} {CurrencyCode}";
}

/// <summary>A quantity converted to the product's base unit (decimal(18,4)).</summary>
public readonly record struct Quantity
{
    public decimal Value { get; }

    public Quantity(decimal value)
    {
        Value = decimal.Round(value, 4, MidpointRounding.ToEven);
    }

    /// <summary>Converts an entered quantity: 2 cartons with factor 24 = 48 base units.</summary>
    public static Quantity FromEntered(decimal enteredQty, decimal factorToBase)
    {
        if (factorToBase <= 0)
        {
            throw new DomainException("quantity.factor", "Conversion factor must be greater than zero.");
        }
        return new Quantity(enteredQty * factorToBase);
    }

    public static Quantity operator +(Quantity a, Quantity b) => new(a.Value + b.Value);
    public static Quantity operator -(Quantity a, Quantity b) => new(a.Value - b.Value);
    public static bool operator <(Quantity a, Quantity b) => a.Value < b.Value;
    public static bool operator >(Quantity a, Quantity b) => a.Value > b.Value;
    public static bool operator <=(Quantity a, Quantity b) => a.Value <= b.Value;
    public static bool operator >=(Quantity a, Quantity b) => a.Value >= b.Value;
}
