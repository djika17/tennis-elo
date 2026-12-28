using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace TennisElo.Api.IntegrationTests;

/// <summary>Needs no container: nothing listens on the port of this connection string.</summary>
public sealed class ErrorHandlingTests : IAsyncDisposable
{
    private readonly ApiFactory _factory =
        new("Host=127.0.0.1;Port=1;Database=secret_database;Username=secret_user;Password=secret_password;Timeout=5");

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact]
    public async Task UnreachableDatabase_ReturnsProblemWithoutInternalDetails()
    {
        var response = await _factory.CreateClient().GetAsync("/players");

        await AssertProblemAsync(response, HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret", body);
        Assert.DoesNotContain("127.0.0.1", body);
        Assert.DoesNotContain("Exception", body);
    }

    [Fact]
    public async Task UnknownRoute_ReturnsNotFoundProblem() =>
        await AssertProblemAsync(await _factory.CreateClient().GetAsync("/unknown"), HttpStatusCode.NotFound);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)expectedStatus, problem!.Status);
    }
}
