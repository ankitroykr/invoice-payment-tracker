using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Application.Common;

/// <summary>
/// Saves changes and turns a concurrency conflict into a failed result.
/// </summary>
public static class UnitOfWorkExtensions
{
    /// <summary>
    /// Saves all pending changes, or returns the given error when another request changed the same data first.
    /// </summary>
    /// <param name="unitOfWork">The unit of work to save.</param>
    /// <param name="conflictError">The error to return when the save conflicts with another change.</param>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A success, or a failure with <paramref name="conflictError"/> when nothing was saved.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public static async Task<Result> TrySaveChangesAsync(this IUnitOfWork unitOfWork, Error conflictError,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyException)
        {
            return Result.Failure(conflictError);
        }

        return Result.Success();
    }
}
