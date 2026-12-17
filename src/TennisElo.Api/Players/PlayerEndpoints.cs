using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Api.Common;

namespace TennisElo.Api.Players;

public static class PlayerEndpoints
{
    public static void MapPlayerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/players").WithTags("Players");

        group.MapGet("/", GetPlayers)
            .WithSummary("List players, optionally filtered by name.")
            .ProducesValidationProblem();
        group.MapGet("/{id:int}", GetPlayer)
            .WithSummary("Get a player.");
    }

    private static async Task<Ok<PagedResponse<PlayerResponse>>> GetPlayers(
        PlayerService service,
        CancellationToken cancellationToken,
        [MaxLength(100)] string? search = null,
        [Range(1, Paging.MaxPage)] int page = 1,
        [Range(1, Paging.MaxPageSize)] int pageSize = Paging.DefaultPageSize) =>
        TypedResults.Ok(await service.GetPlayersAsync(search, page, pageSize, cancellationToken));

    private static async Task<Results<Ok<PlayerResponse>, NotFound>> GetPlayer(
        int id,
        PlayerService service,
        CancellationToken cancellationToken) =>
        await service.GetPlayerAsync(id, cancellationToken) is { } player
            ? TypedResults.Ok(player)
            : TypedResults.NotFound();
}
