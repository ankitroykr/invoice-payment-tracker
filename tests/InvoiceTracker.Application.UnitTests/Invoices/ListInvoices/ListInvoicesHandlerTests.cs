using InvoiceTracker.Application.Common;
using InvoiceTracker.Application.Invoices;
using InvoiceTracker.Application.Invoices.ListInvoices;
using InvoiceTracker.Domain.Common;

using NSubstitute;

namespace InvoiceTracker.Application.UnitTests.Invoices.ListInvoices;

public sealed class ListInvoicesHandlerTests
{
    private const int ValidLimit = 25;

    private const int InvalidLimit = 0;

    private const int ValidOffset = 0;

    private readonly IInvoiceQueries _invoiceQueries = Substitute.For<IInvoiceQueries>();

    private readonly ListInvoicesQueryValidator _listInvoicesQueryValidator = new();

    private readonly ListInvoicesHandler _handler;

    public ListInvoicesHandlerTests()
    {
        _handler = new ListInvoicesHandler(_listInvoicesQueryValidator, _invoiceQueries);
    }

    [Fact]
    public async Task HandleAsync_ReturnsThePage_WhenQueryIsValid()
    {
        // Arrange
        var query = new ListInvoicesQuery(ValidLimit, ValidOffset, Status: null, CustomerId: null);
        var page = new Page<InvoiceSummaryResponse>([], TotalCount: 0);
        _invoiceQueries.ListInvoicesAsync(query, Arg.Any<CancellationToken>()).Returns(page);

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
        var query = new ListInvoicesQuery(InvalidLimit, ValidOffset, Status: null, CustomerId: null);

        // Act
        var result = await _handler.HandleAsync(query, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        await _invoiceQueries.DidNotReceive()
            .ListInvoicesAsync(Arg.Any<ListInvoicesQuery>(), Arg.Any<CancellationToken>());
    }
}
