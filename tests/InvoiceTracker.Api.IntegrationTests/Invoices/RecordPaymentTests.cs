using System.Net;
using System.Net.Http.Json;

using InvoiceTracker.Api.IntegrationTests.Infrastructure;
using InvoiceTracker.Api.Payments;
using InvoiceTracker.Api.Security;
using InvoiceTracker.Application.Invoices;
using InvoiceTracker.Infrastructure.Data;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceTracker.Api.IntegrationTests.Invoices;

public sealed class RecordPaymentTests(InvoiceTrackerApiFactory factory) : DatabaseTestBase(factory)
{
    private const int InvoiceIdThatDoesNotExist = int.MaxValue;

    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task PostPayment_ReturnsBalanceAndMarksInvoicePartiallyPaid_WhenPaymentIsPartial()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);

        // Act
        var response = await client.PostAsJsonAsync(
            $"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(100m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentResponse>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(payment);
        Assert.Equal(120m, payment.Balance);
        Assert.Equal("GBP", payment.Currency);

        var invoice = await client.GetFromJsonAsync<InvoiceResponse>(
            $"api/invoices/{invoiceId}",
            TestContext.Current.CancellationToken);
        Assert.NotNull(invoice);
        Assert.Equal("PartiallyPaid", invoice.Status);
        Assert.Equal(120m, invoice.Balance);
    }

    [Fact]
    public async Task PostPayment_ReturnsZeroBalanceAndMarksInvoicePaid_WhenPaymentMatchesTotal()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);

        // Act
        var response = await client.PostAsJsonAsync(
            $"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(220m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentResponse>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(payment);
        Assert.Equal(0m, payment.Balance);

        var invoice = await client.GetFromJsonAsync<InvoiceResponse>(
            $"api/invoices/{invoiceId}",
            TestContext.Current.CancellationToken);
        Assert.NotNull(invoice);
        Assert.Equal("Paid", invoice.Status);
        Assert.Equal(0m, invoice.Balance);
    }

    [Fact]
    public async Task PostPayment_ReturnsProblemDetails422_WhenPaymentExceedsBalance()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);

        // Act
        var response = await client.PostAsJsonAsync(
            $"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(220.01m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal("A payment cannot be greater than the invoice balance.", problem.Detail);
    }

    [Fact]
    public async Task PostPayment_ReturnsValidationProblem400_WhenAmountIsNotPositive()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);

        // Act
        var response = await client.PostAsJsonAsync(
            $"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(0m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("Amount"));
    }

    [Fact]
    public async Task PostPayment_ReturnsRemainingBalanceInCurrencyFormat_WhenInvoiceAlreadyHasAPayment()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);
        var firstPayment = await client.PostAsJsonAsync($"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(100m), TestContext.Current.CancellationToken);
        firstPayment.EnsureSuccessStatusCode();

        // Act
        var response = await client.PostAsJsonAsync($"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(50m), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Equal("""{"balance":70.00,"currency":"GBP"}""", json);
    }

    [Fact]
    public async Task PostPayment_ReturnsProblemDetails404_WhenInvoiceDoesNotExist()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);

        // Act
        var response = await client.PostAsJsonAsync($"api/invoices/{InvoiceIdThatDoesNotExist}/payments",
            new RecordPaymentRequest(100m), TestContext.Current.CancellationToken);

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "The invoice was not found.");
    }

    [Fact]
    public async Task PostPayment_ReturnsProblemDetails422_WhenInvoiceIsStillDraft()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();

        // Act
        var response = await client.PostAsJsonAsync($"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(100m), TestContext.Current.CancellationToken);

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity,
            "Payments can only be recorded against an issued invoice.");
    }

    [Fact]
    public async Task PostPayment_ReturnsProblemDetails422_WhenInvoiceIsVoid()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);
        var voidResponse = await client.PostAsync($"api/invoices/{invoiceId}/void", null,
            TestContext.Current.CancellationToken);
        voidResponse.EnsureSuccessStatusCode();

        // Act
        var response = await client.PostAsJsonAsync($"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(100m), TestContext.Current.CancellationToken);

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity,
            "Payments can only be recorded against an issued invoice.");
    }

    [Fact]
    public async Task PostPayment_ReturnsProblemDetails409_WhenInvoiceChangesBeforeThePaymentIsSaved()
    {
        // Arrange
        var client = Factory.CreateAuthenticatedClient(AppRoles.ReadWrite);
        var invoiceId = await client.CreateInvoiceAsync();
        await IssueAsync(client, invoiceId);

        await using var scope = Factory.Services.CreateAsyncScope();
        var connectionString = scope.ServiceProvider.GetRequiredService<InvoiceTrackerDbContext>()
            .Database.GetConnectionString();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var transaction = connection.BeginTransaction();

        // An update lock lets the request read the invoice, but makes it wait when it saves.
        await using var lockInvoice = new SqlCommand(
            "SELECT Id FROM Invoices WITH (UPDLOCK) WHERE Id = @id", connection, transaction);
        lockInvoice.Parameters.AddWithValue("@id", invoiceId);
        await lockInvoice.ExecuteScalarAsync(TestContext.Current.CancellationToken);

        // Act
        var request = client.PostAsJsonAsync($"api/invoices/{invoiceId}/payments",
            new RecordPaymentRequest(100m), TestContext.Current.CancellationToken);
        await WaitUntilBlockedByAsync(connection.ServerProcessId, connectionString, request);

        // Any update gives the invoice a new row version, even when the values stay the same.
        await using var changeInvoice = new SqlCommand(
            "UPDATE Invoices SET CustomerId = CustomerId WHERE Id = @id", connection, transaction);
        changeInvoice.Parameters.AddWithValue("@id", invoiceId);
        await changeInvoice.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        await transaction.CommitAsync(TestContext.Current.CancellationToken);
        var response = await request;

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Conflict,
            "The invoice was changed by another request. Try again.");
    }

    private static async Task WaitUntilBlockedByAsync(int sessionId, string? connectionString, Task request)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var countBlocked = new SqlCommand(
            "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id = @sessionId", connection);
        countBlocked.Parameters.AddWithValue("@sessionId", sessionId);

        while (await countBlocked.ExecuteScalarAsync(TestContext.Current.CancellationToken) is 0)
        {
            Assert.False(request.IsCompleted, "The request finished without waiting for the invoice.");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode statusCode,
        string detail)
    {
        Assert.Equal(statusCode, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.NotNull(problem);
        Assert.Equal(detail, problem.Detail);
    }

    private static async Task IssueAsync(HttpClient client, int invoiceId)
    {
        var response = await client.PostAsJsonAsync(
            $"api/invoices/{invoiceId}/issue",
            new { DueDate = Today.AddDays(30) },
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
