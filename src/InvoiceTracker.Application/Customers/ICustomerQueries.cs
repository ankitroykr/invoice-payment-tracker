using InvoiceTracker.Application.Common;
using InvoiceTracker.Application.Customers.ListCustomers;

namespace InvoiceTracker.Application.Customers;

/// <summary>
/// Reads customers for display, without loading them as domain entities.
/// </summary>
public interface ICustomerQueries
{
    /// <summary>
    /// Gets a customer by their identifier.
    /// </summary>
    /// <param name="id">The customer's identifier.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>The customer with the given identifier,
    /// or <see langword="null"/> if there is no customer with that identifier.</returns>
    Task<CustomerResponse?> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets one page of customers, newest first.
    /// </summary>
    /// <param name="query">The page to get, already validated.</param>
    /// <param name="cancellationToken">A token to cancel the query.</param>
    /// <returns>The customers on the page and how many customers exist in total.</returns>
    Task<Page<CustomerResponse>> ListCustomersAsync(ListCustomersQuery query,
        CancellationToken cancellationToken = default);
}
