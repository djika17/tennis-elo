using System.Net.Http.Json;
using System.Text.Json;

namespace TennisElo.Api.IntegrationTests;

/// <summary>Needs no container: describing the API does not read the database.</summary>
public sealed class OpenApiTests : IAsyncDisposable
{
    private readonly ApiFactory _factory = new("Host=127.0.0.1;Port=1");

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [Fact]
    public async Task Description_OutsideDevelopment_ListsEveryEndpoint()
    {
        var document = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.Equal(
            [
                "/matches",
                "/matches/{id}",
                "/players",
                "/players/{id}",
                "/players/{id}/elo",
                "/players/{id}/elo/history",
                "/players/{id}/stats",
                "/players/{playerId}/head-to-head/{opponentId}",
                "/players/{playerId}/win-probability/{opponentId}",
                "/rankings/elo",
                "/tournaments",
                "/tournaments/{id}"
            ],
            document.GetProperty("paths").EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Description_CitesTheDataSourceAndItsLicence()
    {
        var document = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var description = document.GetProperty("info").GetProperty("description").GetString();
        Assert.Contains("Jeff Sackmann", description);
        Assert.Contains("CC BY-NC-SA 4.0", description);
    }

    [Fact]
    public async Task SwaggerUi_OutsideDevelopment_ReadsTheDescription()
    {
        var client = _factory.CreateClient();

        Assert.Contains("swagger-ui", await client.GetStringAsync("/swagger/index.html"));
        Assert.Contains("/openapi/v1.json", await client.GetStringAsync("/swagger/index.js"));
    }
}
