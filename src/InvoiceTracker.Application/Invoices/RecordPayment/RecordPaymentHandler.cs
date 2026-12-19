using FluentValidation;

using InvoiceTracker.Application.Common;
using InvoiceTracker.Domain.Common;
using InvoiceTracker.Domain.Invoices;

namespace InvoiceTracker.Application.Invoices.RecordPayment;

/// <summary>
/// Handles <see cref="RecordPaymentCommand"/> by appending a payment to an invoice.
/// </summary>
public sealed class RecordPaymentHandler(
    IValidator<RecordPaymentCommand> validator,
    IInvoiceRepository invoiceRepository,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Records a payment and saves the invoice.
    /// </summary>
    public async Task<Result<Money>> HandleAsync(
        RecordPaymentCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure<Money>(validationResult.ToValidationError());
        }

        var invoice = await invoiceRepository.GetByIdAsync(command.InvoiceId, cancellationToken);
        if (invoice is null)
        {
            return Result.Failure<Money>(InvoiceErrors.NotFound);
        }

        var recordResult = invoice.RecordPayment(new Money(command.Amount, invoice.Currency));
        if (!recordResult.IsSuccess)
        {
            return Result.Failure<Money>(recordResult.Error!);
        }

        var saveResult = await unitOfWork.TrySaveChangesAsync(InvoiceErrors.ConcurrentChange, cancellationToken);
        if (!saveResult.IsSuccess)
        {
            return Result.Failure<Money>(saveResult.Error!);
        }

        // Amounts come back from decimal(19,4) as 120.0000. Rounding shows the currency's decimal places: 120.00.
        return Result.Success(invoice.Balance.Round(invoice.CurrencyMinorUnits));
    }
}
