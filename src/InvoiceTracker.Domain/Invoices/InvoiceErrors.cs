using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Domain.Invoices;

/// <summary>
/// The errors returned when an action on an <see cref="Invoice"/> cannot go ahead,
/// because a business rule does not allow it or the invoice does not exist.
/// </summary>
public static class InvoiceErrors
{
    /// <summary>
    /// The invoice is no longer a draft, so it cannot be changed or issued.
    /// </summary>
    public static readonly Error NotDraft =
        Error.BusinessRule("Invoice.NotDraft", "Only a draft invoice can be changed or issued.");

    /// <summary>
    /// The invoice has no lines, so it cannot be issued.
    /// </summary>
    public static readonly Error NoLines =
        Error.BusinessRule("Invoice.NoLines", "An invoice needs at least one line before it can be issued.");

    /// <summary>
    /// The invoice is a draft or already void, so it cannot be voided.
    /// </summary>
    public static readonly Error NotIssued =
        Error.BusinessRule("Invoice.NotIssued", "Only an issued invoice can be voided.");

    /// <summary>
    /// The invoice has payments recorded against it, so it cannot be voided.
    /// </summary>
    public static readonly Error HasPayments =
        Error.BusinessRule("Invoice.HasPayments", "An invoice with payments cannot be voided.");

    /// <summary>
    /// The invoice is a draft or void, so it cannot take payments.
    /// </summary>
    public static readonly Error NotPayable =
        Error.BusinessRule("Invoice.NotPayable", "Payments can only be recorded against an issued invoice.");

    /// <summary>
    /// The payment has more decimal places than the invoice's currency uses.
    /// </summary>
    public static readonly Error PaymentTooPrecise =
        Error.BusinessRule("Invoice.PaymentTooPrecise",
            "The payment has too many decimal places for the invoice currency.");

    /// <summary>
    /// The payment would make the total payments greater than the invoice total.
    /// </summary>
    public static readonly Error Overpayment =
        Error.BusinessRule("Invoice.Overpayment", "A payment cannot be greater than the invoice balance.");

    /// <summary>
    /// The invoice has no remaining balance, so another payment cannot be recorded.
    /// </summary>
    public static readonly Error AlreadyPaid =
        Error.BusinessRule("Invoice.AlreadyPaid", "The invoice has already been paid in full.");

    /// <summary>
    /// The customer the invoice is for does not exist, so the invoice cannot be created.
    /// </summary>
    public static readonly Error CustomerNotFound =
        Error.BusinessRule("Invoice.CustomerNotFound", "The customer for this invoice does not exist.");

    /// <summary>
    /// The invoice's currency is not one the app supports, so the invoice cannot be created.
    /// </summary>
    public static readonly Error CurrencyNotSupported =
        Error.BusinessRule("Invoice.CurrencyNotSupported", "The currency for this invoice is not supported.");

    /// <summary>
    /// Another request changed the invoice after it was loaded, so the action was not saved.
    /// </summary>
    public static readonly Error ConcurrentChange =
        Error.Conflict("Invoice.ConcurrentChange", "The invoice was changed by another request. Try again.");

    /// <summary>
    /// No invoice has the given identifier, so the action cannot go ahead.
    /// </summary>
    public static readonly Error NotFound = Error.NotFound("Invoice.NotFound", "The invoice was not found.");
}
