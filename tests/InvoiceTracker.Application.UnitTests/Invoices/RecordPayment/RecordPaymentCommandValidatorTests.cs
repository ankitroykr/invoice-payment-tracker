using FluentValidation.TestHelper;

using InvoiceTracker.Application.Invoices.RecordPayment;

namespace InvoiceTracker.Application.UnitTests.Invoices.RecordPayment;

public sealed class RecordPaymentCommandValidatorTests
{
    private const int InvalidInvoiceId = 0;

    private const int ValidInvoiceId = 1;

    private const decimal InvalidAmount = 0m;

    private const decimal ValidAmount = 100m;

    private readonly RecordPaymentCommandValidator _validator = new();

    [Fact]
    public void Validate_HasNoErrors_WhenCommandIsValid()
    {
        // Arrange
        var command = new RecordPaymentCommand(ValidInvoiceId, ValidAmount);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_HasInvoiceIdError_WhenInvoiceIdIsNotPositive()
    {
        // Arrange
        var command = new RecordPaymentCommand(InvalidInvoiceId, ValidAmount);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(i => i.InvoiceId);
    }

    [Fact]
    public void Validate_HasAmountError_WhenAmountIsNotPositive()
    {
        // Arrange
        var command = new RecordPaymentCommand(ValidInvoiceId, InvalidAmount);

        // Act
        var result = _validator.TestValidate(command);

        // Assert
        result.ShouldHaveValidationErrorFor(i => i.Amount);
    }
}
