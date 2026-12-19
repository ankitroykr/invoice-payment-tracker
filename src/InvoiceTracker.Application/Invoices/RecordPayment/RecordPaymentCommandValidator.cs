using FluentValidation;

namespace InvoiceTracker.Application.Invoices.RecordPayment;

/// <summary>
/// Validates the input for recording a payment.
/// </summary>
public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    /// <summary>
    /// Requires a positive invoice identifier and payment amount.
    /// </summary>
    public RecordPaymentCommandValidator()
    {
        RuleFor(x => x.InvoiceId).GreaterThan(0);
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}
