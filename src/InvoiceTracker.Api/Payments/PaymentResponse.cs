namespace InvoiceTracker.Api.Payments;

/// <summary>
/// The balance after recording a payment.
/// </summary>
/// <param name="Balance">The remaining amount owed.</param>
/// <param name="Currency">The invoice currency.</param>
public sealed record PaymentResponse(decimal Balance, string Currency);
