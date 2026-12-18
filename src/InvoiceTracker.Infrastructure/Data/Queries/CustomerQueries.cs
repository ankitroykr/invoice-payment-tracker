using InvoiceTracker.Application.Common;
using InvoiceTracker.Application.Customers;
using InvoiceTracker.Application.Customers.ListCustomers;

using Microsoft.EntityFrameworkCore;

namespace InvoiceTracker.Infrastructure.Data.Queries;

public sealed class CustomerQueries(InvoiceTrackerDbContext dbContext) : ICustomerQueries
{
    public async Task<CustomerResponse?> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Email))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Page<CustomerResponse>> ListCustomersAsync(ListCustomersQuery query,
        CancellationToken cancellationToken = default)
    {
        var customers = dbContext.Customers.AsNoTracking();
        var totalCount = await customers.CountAsync(cancellationToken);

        var items = await customers
            .OrderByDescending(c => c.Id)
            .Skip(query.Offset)
            .Take(query.Limit)
            .Select(c => new CustomerResponse(c.Id, c.Name, c.Email))
            .ToListAsync(cancellationToken);

        return new Page<CustomerResponse>(items, totalCount);
    }
}
