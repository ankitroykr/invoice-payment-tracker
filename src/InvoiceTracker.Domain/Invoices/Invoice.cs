using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Domain.Invoices;

/// <summary>
/// A bill to a customer made up of invoice lines, all in one currency. It starts as a draft with no lines.
/// </summary>
public sealed class Invoice : IAggregateRoot
{
    private readonly List<InvoiceLine> _lines = [];
    private readonly List<Payment> _payments = [];

    /// <summary>
    /// The invoice's identifier. The database assigns it when the invoice is saved, so it is 0 on a new invoice.
    /// </summary>
    public int Id { get; private set; }

    /// <summary>
    /// The identifier of the customer the invoice is for.
    /// </summary>
    public int CustomerId { get; private set; }

    /// <summary>
    /// The three-letter uppercase ISO 4217 code every amount on the invoice is in, for example, GBP.
    /// </summary>
    public string Currency { get; private set; }

    /// <summary>
    /// The number of decimal places the currency uses, copied from the currency when the invoice is created,
    /// so later changes to the currency don't change this invoice.
    /// </summary>
    public int CurrencyMinorUnits { get; private set; }

    /// <summary>
    /// The stage the invoice has reached. A new invoice is a <see cref="InvoiceStatus.Draft"/>.
    /// </summary>
    public InvoiceStatus Status { get; private set; }

    /// <summary>
    /// The invoice's number, which is null until the invoice is issued.
    /// </summary>
    public InvoiceNumber? Number { get; private set; }

    /// <summary>
    /// The date the invoice was issued, which is null until the invoice is issued.
    /// </summary>
    public DateOnly? IssueDate { get; private set; }

    /// <summary>
    /// The date payment is due, which is null until the invoice is issued.
    /// </summary>
    public DateOnly? DueDate { get; private set; }

    /// <summary>
    /// The SQL Server row version used to detect concurrent changes.
    /// </summary>
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>
    /// The invoice's lines. Callers can read them but not add or remove them directly.
    /// </summary>
    public IReadOnlyCollection<InvoiceLine> Lines => _lines.AsReadOnly();

    /// <summary>
    /// The payments recorded against the invoice. Existing entries are never changed or removed.
    /// </summary>
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    /// <summary>
    /// The sum of the line totals, in the invoice's currency. It is 0 when the invoice has no lines.
    /// </summary>
    public Money Total => new(_lines.Sum(invoiceLine => invoiceLine.Total), Currency);

    /// <summary>
    /// The remaining amount owed, after all recorded payments. It is 0 when the invoice is void.
    /// </summary>
    public Money Balance => Status == InvoiceStatus.Void
        ? new Money(0m, Currency)
        : Total - new Money(_payments.Sum(payment => payment.Amount), Currency);

    private Invoice(int customerId, string currency, int currencyMinorUnits)
    {
        CustomerId = customerId;
        Currency = currency;
        CurrencyMinorUnits = currencyMinorUnits;
        Status = InvoiceStatus.Draft;
    }

    /// <summary>
    /// Creates a draft invoice with no lines and checks the customer identifier and currency are valid.
    /// </summary>
    /// <param name="customerId">The identifier of the customer the invoice is for, 1 or more.</param>
    /// <param name="currency">A three-letter uppercase ISO 4217 code, for example, GBP.</param>
    /// <param name="currencyMinorUnits">The number of decimal places the currency uses, from 0 to 4.</param>
    /// <returns>A new draft <see cref="Invoice"/> for the given customer and currency.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The customer identifier is 0 or less, or the minor units are below 0 or above 4.
    /// </exception>
    /// <exception cref="ArgumentNullException">The currency is null.</exception>
    /// <exception cref="ArgumentException">
    /// The currency is empty, whitespace, or not three uppercase letters.
    /// </exception>
    public static Invoice Create(int customerId, string currency, int currencyMinorUnits)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(customerId);
        Money.ThrowIfInvalidCode(currency);
        ArgumentOutOfRangeException.ThrowIfNegative(currencyMinorUnits);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(currencyMinorUnits, Money.MaxMinorUnits);

        return new Invoice(customerId, currency, currencyMinorUnits);
    }

    /// <summary>
    /// Adds a line to the invoice while it is still a draft.
    /// </summary>
    /// <param name="description">What the line is for, for example, the goods or service supplied.</param>
    /// <param name="quantity">How many units the line is for, more than 0.</param>
    /// <param name="unitPrice">The price of one unit, 0 or more, in the invoice's currency.</param>
    /// <returns>
    /// A success, or a failure with <see cref="InvoiceErrors.NotDraft"/> when the invoice is no longer a draft.
    /// </returns>
    /// <exception cref="ArgumentNullException">The description or unit price is null.</exception>
    /// <exception cref="ArgumentException">
    /// The description is empty or whitespace, or the unit price is in a different currency from the invoice.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The quantity is 0 or less, or the unit price is negative.
    /// </exception>
    public Result AddLine(string description, decimal quantity, Money unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentNullException.ThrowIfNull(unitPrice);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice.Amount);

        if (unitPrice.Currency != Currency)
        {
            throw new ArgumentException(
                $"The unit price currency {unitPrice.Currency} must match invoice currency {Currency}.",
                nameof(unitPrice));
        }

        if (Status != InvoiceStatus.Draft)
        {
            return Result.Failure(InvoiceErrors.NotDraft);
        }

        _lines.Add(new InvoiceLine(description, quantity, unitPrice, CurrencyMinorUnits));

        return Result.Success();
    }

    /// <summary>
    /// Issues a draft invoice: gives it a number and its issue and due dates, and moves it to
    /// <see cref="InvoiceStatus.Issued"/>.
    /// </summary>
    /// <param name="sequence">The invoice's place in the issue year's counter, 1 or more.</param>
    /// <param name="issueDate">The date the invoice is issued. Its year becomes part of the invoice number.</param>
    /// <param name="dueDate">The date payment is due, on or after the issue date.</param>
    /// <returns>
    /// A success, or a failure with <see cref="InvoiceErrors.NotDraft"/> when the invoice is no longer a draft,
    /// or <see cref="InvoiceErrors.NoLines"/> when it has no lines.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The due date is before the issue date, or the sequence is less than 1.
    /// </exception>
    public Result Issue(int sequence, DateOnly issueDate, DateOnly dueDate)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(dueDate, issueDate);

        var result = CanIssue();

        if (!result.IsSuccess)
        {
            return result;
        }

        Number = new InvoiceNumber(issueDate.Year, sequence);
        IssueDate = issueDate;
        DueDate = dueDate;
        Status = InvoiceStatus.Issued;

        return Result.Success();
    }

    /// <summary>
    /// Cancels an issued invoice and moves it to <see cref="InvoiceStatus.Void"/>, so nothing is owed on it.
    /// </summary>
    /// <returns>
    /// A success, or a failure with <see cref="InvoiceErrors.HasPayments"/> when a payment has been recorded,
    /// or <see cref="InvoiceErrors.NotIssued"/> when the invoice is a draft or already void.
    /// </returns>
    public Result Void()
    {
        if (_payments.Count > 0)
        {
            return Result.Failure(InvoiceErrors.HasPayments);
        }

        if (Status != InvoiceStatus.Issued)
        {
            return Result.Failure(InvoiceErrors.NotIssued);
        }

        Status = InvoiceStatus.Void;

        return Result.Success();
    }

    /// <summary>
    /// Records a payment against an issued invoice and updates its paid status.
    /// </summary>
    /// <param name="payment">The positive payment amount in the invoice's currency.</param>
    /// <returns>
    /// A success, or a failure with <see cref="InvoiceErrors.NotPayable"/>,
    /// <see cref="InvoiceErrors.AlreadyPaid"/>, <see cref="InvoiceErrors.PaymentTooPrecise"/>
    /// or <see cref="InvoiceErrors.Overpayment"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">The payment is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The payment amount is 0 or less.</exception>
    /// <exception cref="ArgumentException">The payment is in a different currency.</exception>
    public Result RecordPayment(Money payment)
    {
        ArgumentNullException.ThrowIfNull(payment);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(payment.Amount);

        if (payment.Currency != Currency)
        {
            throw new ArgumentException(
                $"The payment currency {payment.Currency} must match invoice currency {Currency}.",
                nameof(payment));
        }

        if (Status == InvoiceStatus.Draft || Status == InvoiceStatus.Void)
        {
            return Result.Failure(InvoiceErrors.NotPayable);
        }

        if (Status == InvoiceStatus.Paid)
        {
            return Result.Failure(InvoiceErrors.AlreadyPaid);
        }

        if (payment != payment.Round(CurrencyMinorUnits))
        {
            return Result.Failure(InvoiceErrors.PaymentTooPrecise);
        }

        if (payment.Amount > Balance.Amount)
        {
            return Result.Failure(InvoiceErrors.Overpayment);
        }

        _payments.Add(new Payment(payment));
        Status = Balance.Amount == 0 ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;

        return Result.Success();
    }

    /// <summary>
    /// Checks whether the invoice can be issued, without changing it.
    /// </summary>
    /// <returns>
    /// A success, or a failure with <see cref="InvoiceErrors.NotDraft"/> when the invoice is no longer a draft,
    /// or <see cref="InvoiceErrors.NoLines"/> when it has no lines.
    /// </returns>
    public Result CanIssue()
    {
        if (Status != InvoiceStatus.Draft)
        {
            return Result.Failure(InvoiceErrors.NotDraft);
        }

        if (_lines.Count == 0)
        {
            return Result.Failure(InvoiceErrors.NoLines);
        }

        return Result.Success();
    }
}
