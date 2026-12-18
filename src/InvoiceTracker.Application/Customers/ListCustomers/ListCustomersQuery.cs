namespace InvoiceTracker.Application.Customers.ListCustomers;

/// <summary>
/// The request for one page of customers.
/// </summary>
/// <param name="Limit">The most customers to return.</param>
/// <param name="Offset">How many customers to skip before the page starts.</param>
public sealed record ListCustomersQuery(int Limit, int Offset);
