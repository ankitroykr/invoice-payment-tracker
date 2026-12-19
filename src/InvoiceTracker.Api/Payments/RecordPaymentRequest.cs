namespace InvoiceTracker.Api.Payments;

/// <summary>
/// The amount to record against an invoice.
/// </summary>
/// <param name="Amount">The positive amount in the invoice's currency.</param>
public sealed record RecordPaymentRequest(decimal Amount);
