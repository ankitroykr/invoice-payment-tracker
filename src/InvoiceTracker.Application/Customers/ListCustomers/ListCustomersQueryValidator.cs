using FluentValidation;

namespace InvoiceTracker.Application.Customers.ListCustomers;

/// <summary>
/// Validates the input of a <see cref="ListCustomersQuery"/> before it is run.
/// </summary>
public sealed class ListCustomersQueryValidator : AbstractValidator<ListCustomersQuery>
{
    /// <summary>
    /// Sets up the rules: the limit must be from 1 to 100, and the offset must be from 0 to
    /// <c>int.MaxValue - 100</c> so calculating the next page offset cannot overflow.
    /// </summary>
    public ListCustomersQueryValidator()
    {
        RuleFor(x => x.Limit).GreaterThanOrEqualTo(1);
        RuleFor(x => x.Limit).LessThanOrEqualTo(100);
        RuleFor(x => x.Offset).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Offset).LessThanOrEqualTo(int.MaxValue - 100);
    }
}
