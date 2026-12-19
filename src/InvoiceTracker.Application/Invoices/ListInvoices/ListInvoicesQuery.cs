namespace InvoiceTracker.Application.Invoices.ListInvoices;

/// <summary>
/// The request for one page of invoices, newest first, optionally filtered.
/// </summary>
/// <param name="Limit">The most invoices to return, from 1 to 100.</param>
/// <param name="Offset">How many invoices to skip before the page starts, 0 or more.</param>
/// <param name="Status">Only invoices with this status: Draft, Issued, PartiallyPaid, Paid or Void; or <see langword="null"/> for any status.</param>
/// <param name="CustomerId">Only invoices for this customer, or <see langword="null"/> for any customer.</param>
public sealed record ListInvoicesQuery(int Limit, int Offset, string? Status, int? CustomerId);
