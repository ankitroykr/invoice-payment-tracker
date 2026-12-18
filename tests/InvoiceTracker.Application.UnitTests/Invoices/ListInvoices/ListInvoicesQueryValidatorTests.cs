using FluentValidation.TestHelper;

using InvoiceTracker.Application.Invoices.ListInvoices;

namespace InvoiceTracker.Application.UnitTests.Invoices.ListInvoices;

public sealed class ListInvoicesQueryValidatorTests
{
    private const int InvalidOffset = -1;

    private const int MaximumOffset = int.MaxValue - 100;

    private const int ValidLimit = 25;

    private const int ValidOffset = 0;

    private readonly ListInvoicesQueryValidator _validator = new();

    [Fact]
    public void Validate_HasNoErrors_WhenQueryIsValid()
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, ValidOffset, Status: null, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Validate_HasLimitError_WhenLimitIsOutOfRange(int limit)
    {
        // Arrange
        var query = new ListInvoicesQuery(limit, ValidOffset, Status: null, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(q => q.Limit);
    }

    [Fact]
    public void Validate_HasOffsetError_WhenOffsetIsNegative()
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, InvalidOffset, Status: null, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(q => q.Offset);
    }

    [Fact]
    public void Validate_HasNoErrors_WhenOffsetIsAtMaximum()
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, MaximumOffset, Status: null, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_HasOffsetError_WhenOffsetIsTooLarge()
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, MaximumOffset + 1, Status: null, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(q => q.Offset);
    }

    [Theory]
    [InlineData("Issued")]
    [InlineData("issued")]
    public void Validate_HasNoErrors_WhenStatusIsKnown(string status)
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, ValidOffset, status, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("Isued")]
    [InlineData("Sent")]
    [InlineData("1")]
    [InlineData("")]
    public void Validate_HasStatusError_WhenStatusIsUnknown(string status)
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, ValidOffset, status, CustomerId: null);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(q => q.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_HasCustomerIdError_WhenCustomerIdIsNotPositive(int customerId)
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, ValidOffset, Status: null, customerId);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(q => q.CustomerId);
    }
}
