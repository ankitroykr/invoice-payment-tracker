using InvoiceTracker.Application.Common;
using InvoiceTracker.Application.Invoices.ListInvoices;

namespace InvoiceTracker.Application.Invoices;

/// <summary>
/// Reads invoices for display.
/// </summary>
public interface IInvoiceQueries
{
    /// <summary>
    /// Gets an invoice and its lines by the invoice's identifier.
    /// </summary>
    /// <param name="id">The invoice's identifier.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>The invoice with the given identifier,
    /// or <see langword="null"/> if there is no invoice with that identifier.</returns>
    Task<InvoiceResponse?> GetInvoiceByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one page of invoices, newest first, that match the query's filters.
    /// </summary>
    /// <param name="query">The page to get and the filters, already validated.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>The invoices on the page and how many match the filters in total.</returns>
    Task<Page<InvoiceSummaryResponse>> ListInvoicesAsync(ListInvoicesQuery query,
        CancellationToken cancellationToken = default);
}
