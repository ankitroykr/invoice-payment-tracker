namespace InvoiceTracker.Application.Invoices.RecordPayment;

/// <summary>
/// Records a payment against an invoice.
/// </summary>
/// <param name="InvoiceId">The invoice receiving the payment.</param>
/// <param name="Amount">The positive payment amount in the invoice's currency.</param>
public sealed record RecordPaymentCommand(int InvoiceId, decimal Amount);
