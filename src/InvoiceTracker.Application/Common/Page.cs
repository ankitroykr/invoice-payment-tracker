namespace InvoiceTracker.Application.Common;

/// <summary>
/// One page of a list, with the number of items in the whole list.
/// </summary>
/// <typeparam name="T">The type of the items.</typeparam>
/// <param name="Items">The items on this page, in list order.</param>
/// <param name="TotalCount">How many items match the filters across all pages.</param>
public sealed record Page<T>(IReadOnlyList<T> Items, int TotalCount);
