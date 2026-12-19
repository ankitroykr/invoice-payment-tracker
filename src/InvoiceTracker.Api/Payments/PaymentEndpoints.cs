using InvoiceTracker.Api.Security;
using InvoiceTracker.Application.Invoices.RecordPayment;
using InvoiceTracker.Domain.Common;

namespace InvoiceTracker.Api.Payments;

/// <summary>
/// Maps the payments API.
/// </summary>
public static class PaymentEndpoints
{
    /// <summary>
    /// Maps the payment endpoints as a group under an invoice.
    /// </summary>
    /// <param name="endpoints">The route builder to add the endpoints to.</param>
    /// <returns>The same route builder, so calls can be chained.</returns>
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var payments = endpoints.MapGroup("/api/invoices/{invoiceId:int}/payments")
            .WithTags("Payments")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        payments.MapPost("", RecordPaymentAsync)
            .RequireAuthorization(Policies.CanWrite)
            .WithSummary("Records a full or partial payment against an issued invoice.")
            .Produces<PaymentResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return endpoints;
    }

    private static async Task<IResult> RecordPaymentAsync(int invoiceId, RecordPaymentRequest request,
        RecordPaymentHandler handler, CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new RecordPaymentCommand(invoiceId, request.Amount), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(new PaymentResponse(result.Value.Amount, result.Value.Currency))
            : ToProblem(result.Error!);
    }

    private static IResult ToProblem(Error error)
    {
        if (error.Type == ErrorType.Validation)
        {
            return Results.ValidationProblem(error.FieldErrors);
        }

        var statusCode = error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError
        };

        return Results.Problem(statusCode: statusCode, detail: error.Message);
    }
}
