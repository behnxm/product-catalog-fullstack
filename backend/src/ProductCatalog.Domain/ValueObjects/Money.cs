using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.ValueObjects;

public sealed class Money : ValueObject
{
    public decimal Amount { get; private set; }

    public string Currency { get; private set; } = "USD";

    private Money()
    {
    }

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create(decimal amount, string currency = "USD")
    {
        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new DomainValidationException("Currency code is required.");
        }

        var normalizedCurrency = currency.Trim().ToUpperInvariant();
        if (normalizedCurrency.Length != 3 || !normalizedCurrency.All(char.IsAsciiLetter))
        {
            throw new DomainValidationException("Currency must be a valid 3-letter ISO 4217 code.");
        }

        var rounded = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        return new Money(rounded, normalizedCurrency);
    }

    public static Money NonNegative(decimal amount, string currency = "USD")
    {
        if (amount < 0)
        {
            throw new DomainValidationException("Monetary amount cannot be negative.");
        }

        return Create(amount, currency);
    }

    public Money Add(decimal delta) => Create(Amount + delta, Currency);

    public static Money Zero(string currency = "USD") => Create(0m, currency);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
