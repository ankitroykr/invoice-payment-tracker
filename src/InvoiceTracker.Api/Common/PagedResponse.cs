namespace InvoiceTracker.Api.Common;

/// <summary>
/// One page of a list as returned to API callers.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="Items">The items on this page, in list order.</param>
/// <param name="TotalCount">How many items match the filters across all pages.</param>
/// <param name="NextLink">The link to the next page, with the same filters,
/// or <see langword="null"/> on the last page.</param>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, string? NextLink);
