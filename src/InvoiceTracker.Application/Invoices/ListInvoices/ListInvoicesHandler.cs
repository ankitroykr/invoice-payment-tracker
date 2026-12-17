using FluentValidation;

using InvoiceTracker.Application.Common;
using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Application.Invoices.ListInvoices;

/// <summary>
/// Handles <see cref="ListInvoicesQuery"/> by reading one page of invoices.
/// </summary>
/// <param name="validator">Validates the query.</param>
/// <param name="invoiceQueries">Reads the page of invoices.</param>
public sealed class ListInvoicesHandler(
    IValidator<ListInvoicesQuery> validator,
    IInvoiceQueries invoiceQueries)
{
    /// <summary>
    /// Gets the page of invoices the query asks for.
    /// </summary>
    /// <param name="query">The page to get and the filters.</param>
    /// <param name="cancellationToken">Cancels the validation and the read.</param>
    /// <returns>
    /// The page of invoices, or a validation error with field errors when the query is invalid.
    /// </returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<Result<Page<InvoiceSummaryResponse>>> HandleAsync(ListInvoicesQuery query,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<Page<InvoiceSummaryResponse>>(validationResult.ToValidationError());
        }

        var page = await invoiceQueries.ListInvoicesAsync(query, cancellationToken);

        return Result.Success(page);
    }
}
