using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace TennisElo.Api.IntegrationTests;

[Collection(PostgreSqlCollection.Name)]
public abstract class ApiTestBase(PostgreSqlFixture database) : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFactory _factory = new(database.ConnectionString);

    protected PostgreSqlFixture Database { get; } = database;

    protected HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Database.ClearAsync();
        Client = _factory.CreateClient();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    protected async Task SaveAsync(params object[] entities)
    {
        await using var context = Database.CreateContext();
        context.AddRange(entities);
        await context.SaveChangesAsync();
    }

    protected async Task<T> GetAsync<T>(string url) =>
        (await Client.GetFromJsonAsync<T>(url, JsonOptions))!;

    protected async Task AssertProblemAsync(string url, HttpStatusCode expectedStatus)
    {
        var response = await Client.GetAsync(url);

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)expectedStatus, problem!.Status);
    }
}
