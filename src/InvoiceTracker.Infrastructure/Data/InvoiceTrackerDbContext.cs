using InvoiceTracker.Domain.Common;
using InvoiceTracker.Domain.Currencies;
using InvoiceTracker.Domain.Customers;
using InvoiceTracker.Domain.Invoices;

using Microsoft.EntityFrameworkCore;

namespace InvoiceTracker.Infrastructure.Data;

public class InvoiceTrackerDbContext(DbContextOptions<InvoiceTrackerDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Customer> Customers { get; set; }

    public DbSet<Invoice> Invoices { get; set; }

    public DbSet<Currency> Currencies { get; set; }

    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InvoiceTrackerDbContext).Assembly);
    }
}
