using InvoiceTracker.Application.Common;
using InvoiceTracker.Application.Invoices;
using InvoiceTracker.Application.Invoices.ListInvoices;
using InvoiceTracker.Domain.Invoices;

using Microsoft.EntityFrameworkCore;

namespace InvoiceTracker.Infrastructure.Data.Queries;

public sealed class InvoiceQueries(InvoiceTrackerDbContext dbContext) : IInvoiceQueries
{
    public async Task<InvoiceResponse?> GetInvoiceByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // Loads the invoice and maps it in memory, because the invoice number format and the totals
        // are domain code that SQL can't run.
        var invoice = await dbContext.Invoices
            .AsNoTracking()
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .SingleOrDefaultAsync(i => i.Id == id, cancellationToken);

        return invoice is null ? null : MapToResponse(invoice);
    }

    public async Task<Page<InvoiceSummaryResponse>> ListInvoicesAsync(ListInvoicesQuery query,
        CancellationToken cancellationToken = default)
    {
        var invoices = dbContext.Invoices.AsNoTracking();

        if (query.Status is not null)
        {
            var status = Enum.Parse<InvoiceStatus>(query.Status, ignoreCase: true);
            invoices = invoices.Where(i => i.Status == status);
        }

        if (query.CustomerId is not null)
        {
            invoices = invoices.Where(i => i.CustomerId == query.CustomerId);
        }

        var totalCount = await invoices.CountAsync(cancellationToken);

        // The total is summed in SQL so the lines aren't loaded. The number is formatted after the query,
        // because its format is domain code that SQL can't run.
        var rows = await invoices
            .OrderByDescending(i => i.Id)
            .Skip(query.Offset)
            .Take(query.Limit)
            .Select(i => new
            {
                i.Id,
                i.CustomerId,
                i.Number,
                i.Status,
                i.Currency,
                i.CurrencyMinorUnits,
                i.IssueDate,
                i.DueDate,
                Total = i.Lines.Sum(l => l.Total),
                Paid = i.Payments.Sum(p => p.Amount)
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(row => new InvoiceSummaryResponse(
                row.Id,
                row.CustomerId,
                row.Number?.ToString(),
                row.Status.ToString(),
                row.Currency,
                row.IssueDate,
                row.DueDate,
                Math.Round(row.Total, row.CurrencyMinorUnits))
            {
                // The same rule as Invoice.Balance: nothing is owed on a void invoice.
                Balance = row.Status == InvoiceStatus.Void
                    ? 0m
                    : Math.Round(row.Total - row.Paid, row.CurrencyMinorUnits)
            })
            .ToList();

        return new Page<InvoiceSummaryResponse>(items, totalCount);
    }

    private static InvoiceResponse MapToResponse(Invoice invoice)
    {
        // Totals are already rounded but come back from decimal(19,4) as 220.0000. Rounding again
        // doesn't change them, it just shows them with the currency's decimal places: 220.00.
        var minorUnits = invoice.CurrencyMinorUnits;

        return new InvoiceResponse(
            invoice.Id,
            invoice.CustomerId,
            invoice.Number?.ToString(),
            invoice.Status.ToString(),
            invoice.Currency,
            invoice.IssueDate,
            invoice.DueDate,
            invoice.Total.Round(minorUnits).Amount,
            [
                .. invoice.Lines.Select(invoiceLine => new InvoiceLineResponse(
                    invoiceLine.Description,
                    invoiceLine.Quantity,
                    invoiceLine.UnitPrice,
                    Math.Round(invoiceLine.Total, minorUnits)))
            ]) { Balance = invoice.Balance.Round(minorUnits).Amount };
    }
}
