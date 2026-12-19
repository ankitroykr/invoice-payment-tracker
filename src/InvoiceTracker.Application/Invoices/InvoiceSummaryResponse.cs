namespace InvoiceTracker.Application.Invoices;

/// <summary>
/// An invoice in a list, without its lines.
/// </summary>
/// <param name="Id">The invoice's identifier, assigned by the database.</param>
/// <param name="CustomerId">The identifier of the customer the invoice is for.</param>
/// <param name="Number">The invoice number, for example, INV-2026-0001, or <see langword="null"/> while it is a draft.</param>
/// <param name="Status">The invoice's status: Draft, Issued, PartiallyPaid, Paid or Void.</param>
/// <param name="Currency">The three-letter currency code the total is in.</param>
/// <param name="IssueDate">The date the invoice was issued, or <see langword="null"/> while it is a draft.</param>
/// <param name="DueDate">The date payment is due, or <see langword="null"/> while it is a draft.</param>
/// <param name="Total">The sum of all line totals.</param>
public sealed record InvoiceSummaryResponse(
    int Id,
    int CustomerId,
    string? Number,
    string Status,
    string Currency,
    DateOnly? IssueDate,
    DateOnly? DueDate,
    decimal Total)
{
    /// <summary>
    /// The remaining amount owed. It is 0 when the invoice is void.
    /// </summary>
    public decimal Balance { get; init; }
}
