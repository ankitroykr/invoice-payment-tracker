using FluentValidation;

using InvoiceTracker.Application.Customers.CreateCustomer;
using InvoiceTracker.Application.Customers.ListCustomers;
using InvoiceTracker.Application.Invoices.CreateInvoice;
using InvoiceTracker.Application.Invoices.IssueInvoice;
using InvoiceTracker.Application.Invoices.ListInvoices;
using InvoiceTracker.Application.Invoices.RecordPayment;
using InvoiceTracker.Application.Invoices.VoidInvoice;

using Microsoft.Extensions.DependencyInjection;

namespace InvoiceTracker.Application;

/// <summary>
/// Registers the Application layer's services with the dependency injection container.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the validators and handlers, all with a scoped lifetime.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<CreateCustomerHandler>();

        services.AddScoped<ListCustomersHandler>();

        services.AddScoped<CreateInvoiceHandler>();

        services.AddScoped<IssueInvoiceHandler>();

        services.AddScoped<VoidInvoiceHandler>();

        services.AddScoped<ListInvoicesHandler>();

        services.AddScoped<RecordPaymentHandler>();

        return services;
    }
}
