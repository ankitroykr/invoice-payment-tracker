using System.Net;
using System.Net.Http.Json;

using InvoiceTracker.Api.Common;
using InvoiceTracker.Api.IntegrationTests.Infrastructure;
using InvoiceTracker.Api.Security;
using InvoiceTracker.Application.Customers;

using Microsoft.AspNetCore.Mvc;

namespace InvoiceTracker.Api.IntegrationTests.Customers;

public sealed class ListCustomersTests(InvoiceTrackerApiFactory factory) : DatabaseTestBase(factory)
{
    [Fact]
    public async Task GetCustomers_Returns200WithNewestFirstAndNextLink_WhenThereAreMoreCustomersThanLimit()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        await client.CreateCustomerAsync();
        var newestCustomerId = await client.CreateCustomerAsync();

        // Act
        var response = await client.GetAsync("api/customers?limit=1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponse<CustomerResponse>>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(page);
        var customer = Assert.Single(page.Items);
        Assert.Equal(newestCustomerId, customer.Id);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal("/api/customers?limit=1&offset=1", page.NextLink);
    }

    [Fact]
    public async Task GetCustomers_ReturnsNullNextLink_WhenPageIsTheLast()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var customerId = await client.CreateCustomerAsync();

        // Act
        var page = await client.GetFromJsonAsync<PagedResponse<CustomerResponse>>(
            "api/customers", TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(page);
        var customer = Assert.Single(page.Items);
        Assert.Equal(customerId, customer.Id);
        Assert.Equal(1, page.TotalCount);
        Assert.Null(page.NextLink);
    }

    [Fact]
    public async Task GetCustomers_ReturnsValidationProblem400_WhenLimitIsOutOfRange()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.Read);

        // Act
        var response = await client.GetAsync("api/customers?limit=101", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("Limit"));
    }
}
