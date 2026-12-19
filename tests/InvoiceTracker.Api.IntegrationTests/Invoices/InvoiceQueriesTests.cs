using InvoiceTracker.Api.IntegrationTests.Infrastructure;
using InvoiceTracker.Application.Invoices;
using InvoiceTracker.Application.Invoices.ListInvoices;
using InvoiceTracker.Domain.Common;
using InvoiceTracker.Domain.Customers;
using InvoiceTracker.Domain.Invoices;

using Microsoft.Extensions.DependencyInjection;

namespace InvoiceTracker.Api.IntegrationTests.Invoices;

public sealed class InvoiceQueriesTests(InvoiceTrackerApiFactory factory) : DatabaseTestBase(factory)
{
    private const string Currency = "GBP";

    private const int MinorUnits = 2;

    private const int Limit = 25;

    private static readonly DateOnly IssueDate = new(2026, 11, 9);

    private static readonly DateOnly DueDate = new(2026, 12, 9);

    [Fact]
    public async Task ListInvoicesAsync_ReturnsSummaryWithNumberAndTotal_WhenInvoiceIsIssued()
    {
        // Arrange
        await using var scope = Factory.Services.CreateAsyncScope();
        var customerId = await AddCustomerAsync(scope.ServiceProvider, "Contoso Coffee", "accounts@contoso.example");
        var invoiceId = await AddInvoiceAsync(scope.ServiceProvider, customerId, issueSequence: 1);
        var invoiceQueries = scope.ServiceProvider.GetRequiredService<IInvoiceQueries>();
        var query = new ListInvoicesQuery(Limit, 0, Status: null, CustomerId: null);

        // Act
        var page = await invoiceQueries.ListInvoicesAsync(query, TestContext.Current.CancellationToken);

        // Assert
        var invoice = Assert.Single(page.Items);
        Assert.Equal(
            new InvoiceSummaryResponse(invoiceId, customerId, "INV-2026-0001", "Issued", Currency, IssueDate,
                DueDate, 277.50m)
            {
                Balance = 277.50m
            },
            invoice);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task ListInvoicesAsync_ReturnsRequestedPageNewestFirst_WhenThereAreMoreInvoicesThanLimit()
    {
        // Arrange
        await using var scope = Factory.Services.CreateAsyncScope();
        var customerId = await AddCustomerAsync(scope.ServiceProvider, "Contoso Coffee", "accounts@contoso.example");
        await AddInvoiceAsync(scope.ServiceProvider, customerId);
        var middleInvoiceId = await AddInvoiceAsync(scope.ServiceProvider, customerId);
        await AddInvoiceAsync(scope.ServiceProvider, customerId);
        var invoiceQueries = scope.ServiceProvider.GetRequiredService<IInvoiceQueries>();
        var query = new ListInvoicesQuery(Limit: 1, Offset: 1, Status: null, CustomerId: null);

        // Act
        var page = await invoiceQueries.ListInvoicesAsync(query, TestContext.Current.CancellationToken);

        // Assert
        var invoice = Assert.Single(page.Items);
        Assert.Equal(middleInvoiceId, invoice.Id);
        Assert.Equal(3, page.TotalCount);
    }

    [Fact]
    public async Task ListInvoicesAsync_ReturnsOnlyMatchingInvoices_WhenStatusIsGivenInAnyCase()
    {
        // Arrange
        await using var scope = Factory.Services.CreateAsyncScope();
        var customerId = await AddCustomerAsync(scope.ServiceProvider, "Contoso Coffee", "accounts@contoso.example");
        await AddInvoiceAsync(scope.ServiceProvider, customerId);
        var issuedInvoiceId = await AddInvoiceAsync(scope.ServiceProvider, customerId, issueSequence: 1);
        var invoiceQueries = scope.ServiceProvider.GetRequiredService<IInvoiceQueries>();
        var query = new ListInvoicesQuery(Limit, 0, Status: "issued", CustomerId: null);

        // Act
        var page = await invoiceQueries.ListInvoicesAsync(query, TestContext.Current.CancellationToken);

        // Assert
        var invoice = Assert.Single(page.Items);
        Assert.Equal(issuedInvoiceId, invoice.Id);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task ListInvoicesAsync_ReturnsOnlyTheCustomersInvoices_WhenCustomerIdIsGiven()
    {
        // Arrange
        await using var scope = Factory.Services.CreateAsyncScope();
        var customerId = await AddCustomerAsync(scope.ServiceProvider, "Contoso Coffee", "accounts@contoso.example");
        var otherCustomerId = await AddCustomerAsync(scope.ServiceProvider, "Fabrikam, Inc.", "billing@fabrikam.example");
        var invoiceId = await AddInvoiceAsync(scope.ServiceProvider, customerId);
        await AddInvoiceAsync(scope.ServiceProvider, otherCustomerId);
        var invoiceQueries = scope.ServiceProvider.GetRequiredService<IInvoiceQueries>();
        var query = new ListInvoicesQuery(Limit, 0, Status: null, customerId);

        // Act
        var page = await invoiceQueries.ListInvoicesAsync(query, TestContext.Current.CancellationToken);

        // Assert
        var invoice = Assert.Single(page.Items);
        Assert.Equal(invoiceId, invoice.Id);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task ListInvoicesAsync_ReturnsZeroBalance_WhenInvoiceIsVoid()
    {
        // Arrange
        await using var scope = Factory.Services.CreateAsyncScope();
        var customerId = await AddCustomerAsync(scope.ServiceProvider, "Contoso Coffee", "accounts@contoso.example");
        var invoiceId = await AddInvoiceAsync(scope.ServiceProvider, customerId, issueSequence: 1);
        var invoiceRepository = scope.ServiceProvider.GetRequiredService<IInvoiceRepository>();
        var voidInvoice = await invoiceRepository.GetByIdAsync(invoiceId, TestContext.Current.CancellationToken);
        Assert.NotNull(voidInvoice);
        voidInvoice.Void();
        await invoiceRepository.UnitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        var invoiceQueries = scope.ServiceProvider.GetRequiredService<IInvoiceQueries>();
        var query = new ListInvoicesQuery(Limit, 0, Status: null, CustomerId: null);

        // Act
        var page = await invoiceQueries.ListInvoicesAsync(query, TestContext.Current.CancellationToken);

        // Assert
        var invoice = Assert.Single(page.Items);
        Assert.Equal("Void", invoice.Status);
        Assert.Equal(277.50m, invoice.Total);
        Assert.Equal(0m, invoice.Balance);
    }

    private static async Task<int> AddCustomerAsync(IServiceProvider serviceProvider, string name, string email)
    {
        var customerRepository = serviceProvider.GetRequiredService<ICustomerRepository>();
        var customer = Customer.Create(name, email);
        customerRepository.Add(customer);
        await customerRepository.UnitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        return customer.Id;
    }

    private static async Task<int> AddInvoiceAsync(IServiceProvider serviceProvider, int customerId,
        int? issueSequence = null)
    {
        var invoiceRepository = serviceProvider.GetRequiredService<IInvoiceRepository>();
        var invoice = Invoice.Create(customerId, Currency, MinorUnits);
        invoice.AddLine("Kitchen refit, labour", 7.5m, new Money(37m, Currency));
        if (issueSequence is not null)
        {
            invoice.Issue(issueSequence.Value, IssueDate, DueDate);
        }

        invoiceRepository.Add(invoice);
        await invoiceRepository.UnitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken);
        return invoice.Id;
    }
}
