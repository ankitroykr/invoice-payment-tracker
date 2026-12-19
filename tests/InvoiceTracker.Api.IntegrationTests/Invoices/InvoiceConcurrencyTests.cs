using System.Net.Http.Json;

using InvoiceTracker.Api.IntegrationTests.Infrastructure;
using InvoiceTracker.Api.Security;
using InvoiceTracker.Application.Invoices.IssueInvoice;
using InvoiceTracker.Application.Invoices.RecordPayment;
using InvoiceTracker.Application.Invoices.VoidInvoice;
using InvoiceTracker.Domain.Common;
using InvoiceTracker.Domain.Invoices;

using Microsoft.Extensions.DependencyInjection;

namespace InvoiceTracker.Api.IntegrationTests.Invoices;

/// <summary>
/// Each test loads an invoice, lets another request change it, then acts on the outdated invoice.
/// </summary>
public sealed class InvoiceConcurrencyTests(InvoiceTrackerApiFactory factory) : DatabaseTestBase(factory)
{
    private static readonly DateOnly DueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);

    [Fact]
    public async Task IssueInvoice_ReturnsConcurrentChange_WhenAnotherRequestIssuedItFirst()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await using var scope = Factory.Services.CreateAsyncScope();
        await LoadInvoiceAsync(scope.ServiceProvider, invoiceId);
        await IssueAsync(client, invoiceId);
        var handler = scope.ServiceProvider.GetRequiredService<IssueInvoiceHandler>();

        // Act
        var result = await handler.HandleAsync(new IssueInvoiceCommand(invoiceId, DueDate),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.ConcurrentChange, result.Error);
    }

    [Fact]
    public async Task VoidInvoice_ReturnsConcurrentChange_WhenAnotherRequestVoidedItFirst()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);
        await using var scope = Factory.Services.CreateAsyncScope();
        await LoadInvoiceAsync(scope.ServiceProvider, invoiceId);
        await VoidAsync(client, invoiceId);
        var handler = scope.ServiceProvider.GetRequiredService<VoidInvoiceHandler>();

        // Act
        var result = await handler.HandleAsync(new VoidInvoiceCommand(invoiceId),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.ConcurrentChange, result.Error);
    }

    [Fact]
    public async Task RecordPayment_ReturnsConcurrentChange_WhenAnotherRequestVoidedTheInvoiceFirst()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);
        await using var scope = Factory.Services.CreateAsyncScope();
        await LoadInvoiceAsync(scope.ServiceProvider, invoiceId);
        await VoidAsync(client, invoiceId);
        var handler = scope.ServiceProvider.GetRequiredService<RecordPaymentHandler>();

        // Act
        var result = await handler.HandleAsync(new RecordPaymentCommand(invoiceId, 100m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.ConcurrentChange, result.Error);
    }

    [Fact]
    public async Task SaveChangesAsync_ThrowsConcurrencyException_WhenAnotherPaymentWasSavedFirst()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);
        await PayAsync(invoiceId, 20m);
        await using var scope = Factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IInvoiceRepository>();
        var invoice = await repository.GetByIdAsync(invoiceId, TestContext.Current.CancellationToken);
        Assert.NotNull(invoice);
        await PayAsync(invoiceId, 150m);
        var payment = invoice.RecordPayment(new Money(150m, invoice.Currency));
        Assert.True(payment.IsSuccess);

        // Act and assert
        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            repository.UnitOfWork.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    // The scope's DbContext keeps tracking this copy, so a handler in the same scope works with the outdated version.
    private static async Task LoadInvoiceAsync(IServiceProvider services, int invoiceId)
    {
        var invoice = await services.GetRequiredService<IInvoiceRepository>()
            .GetByIdAsync(invoiceId, TestContext.Current.CancellationToken);
        Assert.NotNull(invoice);
    }

    private async Task PayAsync(int invoiceId, decimal amount)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<RecordPaymentHandler>()
            .HandleAsync(new RecordPaymentCommand(invoiceId, amount), TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
    }

    private static async Task IssueAsync(HttpClient client, int invoiceId)
    {
        var response = await client.PostAsJsonAsync($"api/invoices/{invoiceId}/issue", new { DueDate },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private static async Task VoidAsync(HttpClient client, int invoiceId)
    {
        var response = await client.PostAsync($"api/invoices/{invoiceId}/void", null,
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
