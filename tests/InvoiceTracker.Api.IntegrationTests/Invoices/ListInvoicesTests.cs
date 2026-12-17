using System.Net;
using System.Net.Http.Json;

using InvoiceTracker.Api.Common;
using InvoiceTracker.Api.IntegrationTests.Infrastructure;
using InvoiceTracker.Api.Security;
using InvoiceTracker.Application.Invoices;

using Microsoft.AspNetCore.Mvc;

namespace InvoiceTracker.Api.IntegrationTests.Invoices;

public sealed class ListInvoicesTests(InvoiceTrackerApiFactory factory) : DatabaseTestBase(factory)
{
    [Fact]
    public async Task GetInvoices_Returns200WithNewestFirstAndNextLink_WhenThereAreMoreInvoicesThanLimit()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        await client.CreateInvoiceAsync();
        var newestInvoiceId = await client.CreateInvoiceAsync();

        // Act
        var response = await client.GetAsync("api/invoices?limit=1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponse<InvoiceSummaryResponse>>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(page);
        var invoice = Assert.Single(page.Items);
        Assert.Equal(newestInvoiceId, invoice.Id);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal("/api/invoices?limit=1&offset=1", page.NextLink);
    }

    [Fact]
    public async Task GetInvoices_KeepsFiltersInNextLink_WhenFiltersAreGiven()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        var invoice = await client.GetFromJsonAsync<InvoiceResponse>($"api/invoices/{invoiceId}",
            TestContext.Current.CancellationToken);
        var customerId = invoice!.CustomerId;
        var secondInvoiceResponse = await client.PostAsJsonAsync("api/invoices",
            new
            {
                CustomerId = customerId,
                Currency = "GBP",
                Lines = new[] { new { Description = "Hosting", Quantity = 1m, UnitPrice = 10m } }
            },
            TestContext.Current.CancellationToken);
        secondInvoiceResponse.EnsureSuccessStatusCode();

        // Act
        var page = await client.GetFromJsonAsync<PagedResponse<InvoiceSummaryResponse>>(
            $"api/invoices?limit=1&status=draft&customerId={customerId}", TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(page);
        Assert.Equal($"/api/invoices?limit=1&offset=1&status=draft&customerId={customerId}", page.NextLink);
    }

    [Fact]
    public async Task GetInvoices_ReturnsNullNextLink_WhenPageIsTheLast()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        await client.CreateInvoiceAsync();

        // Act
        var page = await client.GetFromJsonAsync<PagedResponse<InvoiceSummaryResponse>>("api/invoices",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(page);
        Assert.Single(page.Items);
        Assert.Equal(1, page.TotalCount);
        Assert.Null(page.NextLink);
    }

    [Fact]
    public async Task GetInvoices_ReturnsValidationProblem400_WhenLimitIsOutOfRange()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.Read);

        // Act
        var response = await client.GetAsync("api/invoices?limit=101", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("Limit"));
    }
}
