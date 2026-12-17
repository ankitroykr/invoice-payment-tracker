namespace InvoiceTracker.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Base class for integration tests that read or write the database. Resets the database before each test.
/// </summary>
public abstract class DatabaseTestBase(InvoiceTrackerApiFactory factory) : IAsyncLifetime
{
    /// <summary>
    /// The shared factory that hosts the API and the test database.
    /// </summary>
    protected InvoiceTrackerApiFactory Factory { get; } = factory;

    /// <summary>
    /// Resets the database before the test runs.
    /// </summary>
    public async ValueTask InitializeAsync() => await Factory.ResetDatabaseAsync();

    /// <summary>
    /// Does nothing, since the next test resets the database.
    /// </summary>
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
