using InvoiceTracker.Api.IntegrationTests.Infrastructure;

using Microsoft.Net.Http.Headers;

namespace InvoiceTracker.Api.IntegrationTests.Cors;

// Browsers send a preflight request before any API call that carries a token, and only make
// the call if the response allows the website's origin and the Authorization header.
public sealed class CorsTests(InvoiceTrackerApiFactory factory)
{
    private const string WebsiteOrigin = "http://localhost:4200";

    [Fact]
    public async Task Preflight_AllowsWebsiteOrigin_WhenOriginIsTheWebsite()
    {
        // Act
        using var response = await SendPreflightAsync(WebsiteOrigin);

        // Assert
        Assert.Equal(WebsiteOrigin, GetHeaderValues(response, HeaderNames.AccessControlAllowOrigin).SingleOrDefault());
    }

    [Fact]
    public async Task Preflight_AllowsAuthorizationHeader_WhenOriginIsTheWebsite()
    {
        // Act
        using var response = await SendPreflightAsync(WebsiteOrigin);

        // Assert
        Assert.Contains(HeaderNames.Authorization, GetHeaderValues(response, HeaderNames.AccessControlAllowHeaders),
            StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Preflight_ReturnsNoAllowedOrigin_WhenOriginIsAnotherSite()
    {
        // Act
        using var response = await SendPreflightAsync("https://example.com");

        // Assert
        Assert.Empty(GetHeaderValues(response, HeaderNames.AccessControlAllowOrigin));
    }

    private async Task<HttpResponseMessage> SendPreflightAsync(string origin)
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "api/customers");
        request.Headers.Add(HeaderNames.Origin, origin);
        request.Headers.Add(HeaderNames.AccessControlRequestMethod, HttpMethod.Get.Method);
        request.Headers.Add(HeaderNames.AccessControlRequestHeaders, "authorization");

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // A header can arrive as one comma-separated value or as several values.
    private static string[] GetHeaderValues(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values)
            ? [.. values.SelectMany(value => value.Split(',', StringSplitOptions.TrimEntries))]
            : [];
}
