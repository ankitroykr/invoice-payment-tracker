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
        MarkInvoicesWithNewPaymentsAsModified();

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

    // A part payment can leave the invoice row unchanged, and EF Core only checks RowVersion on rows it updates.
    // Updating the invoice with every new payment stops two payments from both using the same balance.
    private void MarkInvoicesWithNewPaymentsAsModified()
    {
        var invoices = ChangeTracker.Entries<Invoice>()
            .Where(entry => entry.State == EntityState.Unchanged
                            && entry.Entity.Payments.Any(payment => payment.Id == 0));

        foreach (var invoice in invoices)
        {
            invoice.Property(i => i.Status).IsModified = true;
        }
    }
}
