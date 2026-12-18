using InvoiceTracker.Application.Common;
using InvoiceTracker.Application.Customers;
using InvoiceTracker.Application.Customers.ListCustomers;
using InvoiceTracker.Domain.Common;

using NSubstitute;

namespace InvoiceTracker.Application.UnitTests.Customers.ListCustomers;

public sealed class ListCustomersHandlerTests
{
    private const int ValidLimit = 25;

    private const int InvalidLimit = 0;

    private const int ValidOffset = 0;

    private readonly ICustomerQueries _customerQueries = Substitute.For<ICustomerQueries>();

    private readonly ListCustomersQueryValidator _listCustomersQueryValidator = new();

    private readonly ListCustomersHandler _handler;

    public ListCustomersHandlerTests()
    {
        _handler = new ListCustomersHandler(_listCustomersQueryValidator, _customerQueries);
    }

    [Fact]
    public async Task HandleAsync_ReturnsThePage_WhenQueryIsValid()
    {
        // Arrange
        var query = new ListCustomersQuery(ValidLimit, ValidOffset);
        var page = new Page<CustomerResponse>([], TotalCount: 0);
        _customerQueries.ListCustomersAsync(query, Arg.Any<CancellationToken>()).Returns(page);

        // Act
        var result = await _handler.HandleAsync(query, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Same(page, result.Value);
    }

    [Fact]
    public async Task HandleAsync_ReturnsValidationError_WhenQueryIsInvalid()
    {
        // Arrange
        var query = new ListCustomersQuery(InvalidLimit, ValidOffset);

        // Act
        var result = await _handler.HandleAsync(query, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        await _customerQueries.DidNotReceive()
            .ListCustomersAsync(Arg.Any<ListCustomersQuery>(), Arg.Any<CancellationToken>());
    }
}
