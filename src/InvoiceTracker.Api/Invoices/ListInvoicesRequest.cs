using InvoiceTracker.Application.Invoices.ListInvoices;

namespace InvoiceTracker.Api.Invoices;

/// <summary>
/// The query string to list invoices one page at a time.
/// </summary>
public sealed class ListInvoicesRequest
{
    /// <summary>
    /// The most invoices to return, from 1 to 100. Defaults to 25.
    /// </summary>
    public int Limit { get; init; } = 25;

    /// <summary>
    /// How many invoices to skip before the page starts, 0 or more. Defaults to 0.
    /// </summary>
    public int Offset { get; init; }

    /// <summary>
    /// Only invoices with this status: Draft, Issued, PartiallyPaid, Paid or Void, in any letter case.
    /// </summary>
    public string? Status { get; init; }

    /// <summary>
    /// Only invoices for this customer.
    /// </summary>
    public int? CustomerId { get; init; }

    /// <summary>
    /// Maps the request to the query the Application layer handles.
    /// </summary>
    /// <returns>A query with the same paging and filters.</returns>
    public ListInvoicesQuery ToQuery() => new(Limit, Offset, Status, CustomerId);
}
