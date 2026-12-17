using InvoiceTracker.Api.IntegrationTests.Infrastructure;
using InvoiceTracker.Domain.Customers;
using InvoiceTracker.Infrastructure.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InvoiceTracker.Api.IntegrationTests.Database;

public sealed class DatabaseResetTests(InvoiceTrackerApiFactory factory)
{
    [Fact]
    public async Task ResetDatabaseAsync_DeletesTestRowsAndKeepsSeededData_WhenTestRowsExist()
    {
        // Arrange
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<InvoiceTrackerDbContext>();
        dbContext.Customers.Add(Customer.Create("Test Customer", "test@example.com"));
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Act
        await factory.ResetDatabaseAsync();

        // Assert
        Assert.False(await dbContext.Customers.AnyAsync(TestContext.Current.CancellationToken));
        Assert.True(await dbContext.Currencies.AnyAsync(TestContext.Current.CancellationToken));
        Assert.NotEmpty(await dbContext.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken));
    }
}
