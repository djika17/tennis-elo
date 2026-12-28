using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TennisElo.Api.IntegrationTests;

/// <summary>
/// What the online host relies on. Nothing listens on the port of this connection string, so these tests
/// also show that the API starts and stays healthy without its database.
/// </summary>
public sealed class HostingTests : IAsyncDisposable
{
    private readonly ApiFactory _factory = new("Host=127.0.0.1;Port=1");

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact]
    public async Task Health_WithoutDatabase_IsOk() =>
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient().GetAsync("/health")).StatusCode);

    [Fact]
    public async Task Home_RedirectsToSwagger()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/swagger", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Description_BehindHttpsProxy_UsesHttps()
    {
        await using var factory = _factory.WithWebHostBuilder(builder =>
            // Same setting as ASPNETCORE_FORWARDEDHEADERS_ENABLED in render.yaml.
            builder.UseSetting("ForwardedHeaders_Enabled", "true"));
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.StartsWith("https://", document.GetProperty("servers")[0].GetProperty("url").GetString());
    }
}
