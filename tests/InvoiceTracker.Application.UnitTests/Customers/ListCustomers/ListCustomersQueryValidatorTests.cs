using FluentValidation.TestHelper;

using InvoiceTracker.Application.Customers.ListCustomers;

namespace InvoiceTracker.Application.UnitTests.Customers.ListCustomers;

public sealed class ListCustomersQueryValidatorTests
{
    private const int ValidLimit = 25;

    private const int ValidOffset = 0;

    private const int MaximumOffset = int.MaxValue - 100;

    private readonly ListCustomersQueryValidator _validator = new();

    [Fact]
    public void Validate_HasNoErrors_WhenQueryIsValid()
    {
        // Arrange
        var query = new ListCustomersQuery(ValidLimit, ValidOffset);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validate_HasError_WhenLimitIsLessThanOne()
    {
        // Arrange
        var query = new ListCustomersQuery(0, ValidOffset);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Limit);
    }

    [Fact]
    public void Validate_HasError_WhenLimitIsGreaterThanOneHundred()
    {
        // Arrange
        var query = new ListCustomersQuery(101, ValidOffset);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Limit);
    }

    [Fact]
    public void Validate_HasError_WhenOffsetIsNegative()
    {
        // Arrange
        var query = new ListCustomersQuery(ValidLimit, -1);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Offset);
    }

    [Fact]
    public void Validate_HasError_WhenOffsetIsTooLarge()
    {
        // Arrange
        var query = new ListCustomersQuery(ValidLimit, MaximumOffset + 1);

        // Act
        var result = _validator.TestValidate(query);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Offset);
    }
}
