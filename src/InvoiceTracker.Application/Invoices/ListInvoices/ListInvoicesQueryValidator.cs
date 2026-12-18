using FluentValidation;

using InvoiceTracker.Domain.Invoices;

namespace InvoiceTracker.Application.Invoices.ListInvoices;

/// <summary>
/// Validates the input of a <see cref="ListInvoicesQuery"/> before it is run.
/// </summary>
public sealed class ListInvoicesQueryValidator : AbstractValidator<ListInvoicesQuery>
{
    /// <summary>
    /// Sets up the rules: the limit must be from 1 to 100, the offset must be from 0 to
    /// <c>int.MaxValue - 100</c> so calculating the next page offset cannot overflow, a status,
    /// when given, must be the name of an <see cref="InvoiceStatus"/>, ignoring letter case, and a
    /// customer identifier, when given, must be positive.
    /// </summary>
    public ListInvoicesQueryValidator()
    {
        RuleFor(x => x.Limit).InclusiveBetween(1, 100);
        RuleFor(x => x.Offset).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Offset).LessThanOrEqualTo(int.MaxValue - 100);
        RuleFor(x => x.Status).IsEnumName(typeof(InvoiceStatus), caseSensitive: false);
        RuleFor(x => x.CustomerId).GreaterThan(0);
    }
}
