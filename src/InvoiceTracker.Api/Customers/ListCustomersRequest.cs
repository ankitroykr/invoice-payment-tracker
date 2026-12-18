using InvoiceTracker.Application.Customers.ListCustomers;

namespace InvoiceTracker.Api.Customers;

/// <summary>
/// The query string to list customers one page at a time.
/// </summary>
public sealed class ListCustomersRequest
{
    /// <summary>
    /// The most customers to return, from 1 to 100. Defaults to 25.
    /// </summary>
    public int Limit { get; init; } = 25;

    /// <summary>
    /// How many customers to skip before the page starts, 0 or more. Defaults to 0.
    /// </summary>
    public int Offset { get; init; }

    /// <summary>
    /// Maps the request to the query the Application layer handles.
    /// </summary>
    /// <returns>A query with the same paging values.</returns>
    public ListCustomersQuery ToQuery() => new(Limit, Offset);
}
