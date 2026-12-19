using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Domain.Invoices;

/// <summary>
/// An immutable payment entry recorded against an invoice.
/// </summary>
public sealed class Payment
{
    private Payment()
    {
    }

    internal Payment(Money amount)
    {
        Amount = amount.Amount;
        Currency = amount.Currency;
    }

    /// <summary>
    /// The payment's database identifier.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    /// The amount paid.
    /// </summary>
    public decimal Amount { get; private set; }

    /// <summary>
    /// The currency of the payment.
    /// </summary>
    public string Currency { get; private set; } = null!;

    /// <summary>
    /// Returns the payment as a money value.
    /// </summary>
    public Money Money => new(Amount, Currency);
}
