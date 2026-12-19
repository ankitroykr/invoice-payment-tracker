namespace InvoiceTracker.Domain.Common;

/// <summary>
/// Indicates that a database update lost an optimistic-concurrency race.
/// </summary>
public sealed class ConcurrencyException : Exception
{
    /// <summary>
    /// Creates a concurrency exception with the original persistence exception.
    /// </summary>
    public ConcurrencyException(Exception innerException)
        : base("The record was changed by another request.", innerException)
    {
    }
}
