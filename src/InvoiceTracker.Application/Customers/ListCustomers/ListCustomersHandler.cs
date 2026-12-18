using FluentValidation;

using InvoiceTracker.Application.Common;
using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Application.Customers.ListCustomers;

/// <summary>
/// Handles <see cref="ListCustomersQuery"/> by reading one page of customers.
/// </summary>
/// <param name="validator">Validates the query.</param>
/// <param name="customerQueries">Reads the page of customers.</param>
public sealed class ListCustomersHandler(
    IValidator<ListCustomersQuery> validator,
    ICustomerQueries customerQueries)
{
    /// <summary>
    /// Gets the page of customers the query asks for.
    /// </summary>
    /// <param name="query">The page to get.</param>
    /// <param name="cancellationToken">Cancels the validation and the read.</param>
    /// <returns>
    /// The page of customers, or a validation error with field errors when the query is invalid.
    /// </returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<Result<Page<CustomerResponse>>> HandleAsync(ListCustomersQuery query,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<Page<CustomerResponse>>(validationResult.ToValidationError());
        }

        var page = await customerQueries.ListCustomersAsync(query, cancellationToken);

        return Result.Success(page);
    }
}
