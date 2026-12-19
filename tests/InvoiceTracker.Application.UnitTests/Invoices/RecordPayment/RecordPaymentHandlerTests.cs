using InvoiceTracker.Application.Invoices.RecordPayment;
using InvoiceTracker.Domain.Common;
using InvoiceTracker.Domain.Invoices;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace InvoiceTracker.Application.UnitTests.Invoices.RecordPayment;

public sealed class RecordPaymentHandlerTests
{
    private const int InvoiceId = 1;

    private const int CustomerId = 1;

    private const string Currency = "GBP";

    private const int MinorUnits = 2;

    private const string LineDescription = "Senior Engineer Onsite";

    private const decimal LineQuantity = 7.5m;

    private const decimal LineUnitPrice = 40m;

    private const decimal InvoiceTotal = 300m;

    private const decimal PartialAmount = 100m;

    private const decimal InvalidAmount = 0m;

    private readonly IInvoiceRepository _invoiceRepository = Substitute.For<IInvoiceRepository>();

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private readonly RecordPaymentCommandValidator _recordPaymentCommandValidator = new();

    private readonly RecordPaymentHandler _handler;

    public RecordPaymentHandlerTests()
    {
        _handler = new RecordPaymentHandler(_recordPaymentCommandValidator, _invoiceRepository, _unitOfWork);
    }

    [Fact]
    public async Task HandleAsync_RecordsPaymentAndReturnsBalance_WhenPaymentIsPartial()
    {
        // Arrange
        var invoice = CreateIssuedInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, PartialAmount),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new Money(InvoiceTotal - PartialAmount, Currency), result.Value);
        Assert.Equal(new Money(PartialAmount, Currency), Assert.Single(invoice.Payments).Money);
        Assert.Equal(InvoiceStatus.PartiallyPaid, invoice.Status);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_MarksInvoicePaidAndReturnsZeroBalance_WhenPaymentMatchesBalance()
    {
        // Arrange
        var invoice = CreateIssuedInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, InvoiceTotal),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(new Money(0m, Currency), result.Value);
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsOverpayment_WhenPaymentExceedsBalance()
    {
        // Arrange
        var invoice = CreateIssuedInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, InvoiceTotal + 0.01m),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.Overpayment, result.Error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsAlreadyPaid_WhenInvoiceIsPaid()
    {
        // Arrange
        var invoice = CreatePaidInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, PartialAmount),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.AlreadyPaid, result.Error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotPayable_WhenInvoiceIsStillDraft()
    {
        // Arrange
        var invoice = CreateDraftInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, PartialAmount),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.NotPayable, result.Error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotPayable_WhenInvoiceIsVoid()
    {
        // Arrange
        var invoice = CreateVoidInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, PartialAmount),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.NotPayable, result.Error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenInvoiceDoesNotExist()
    {
        // Arrange
        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns((Invoice?)null);

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, PartialAmount),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.NotFound, result.Error);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsValidationError_WhenAmountIsNotPositive()
    {
        // Arrange
        var command = new RecordPaymentCommand(InvoiceId, InvalidAmount);

        // Act
        var result = await _handler.HandleAsync(command, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result.Error);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        await _invoiceRepository.DidNotReceive().GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsConcurrentChange_WhenInvoiceWasChangedByAnotherRequest()
    {
        // Arrange
        var invoice = CreateIssuedInvoice();

        _invoiceRepository.GetByIdAsync(InvoiceId, Arg.Any<CancellationToken>())
            .Returns(invoice);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyException(new InvalidOperationException()));

        // Act
        var result = await _handler.HandleAsync(new RecordPaymentCommand(InvoiceId, PartialAmount),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(InvoiceErrors.ConcurrentChange, result.Error);
    }

    private static Invoice CreateDraftInvoice()
    {
        var invoice = Invoice.Create(CustomerId, Currency, MinorUnits);
        _ = invoice.AddLine(LineDescription, LineQuantity, new Money(LineUnitPrice, Currency));
        return invoice;
    }

    private static Invoice CreateIssuedInvoice()
    {
        var invoice = CreateDraftInvoice();
        _ = invoice.Issue(1, new DateOnly(2026, 11, 17), new DateOnly(2026, 12, 17));
        return invoice;
    }

    private static Invoice CreatePaidInvoice()
    {
        var invoice = CreateIssuedInvoice();
        _ = invoice.RecordPayment(new Money(InvoiceTotal, Currency));
        return invoice;
    }

    private static Invoice CreateVoidInvoice()
    {
        var invoice = CreateIssuedInvoice();
        _ = invoice.Void();
        return invoice;
    }
}
