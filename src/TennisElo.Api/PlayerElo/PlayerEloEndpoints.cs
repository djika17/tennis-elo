using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.PlayerElo;

public static class PlayerEloEndpoints
{
    public static void MapPlayerEloEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/players/{id:int}/elo", GetElo)
            .WithTags("Players")
            .WithSummary("Get the Elo ratings of a player and their career peaks, overall and by surface.")
            .WithDescription(
                "Surface ratings only use the matches on the surface. They are not the ratings of /rankings/elo?surface=, " +
                "which are averaged with the overall rating. " +
                "A peak is null when the player has 20 counted matches or fewer (on the surface, for a surface peak), " +
                "because the first ratings vary too much. Its date is the start of the tournament.");

        app.MapGet("/players/{id:int}/elo/history", GetHistory)
            .WithTags("Players")
            .WithSummary("Get the Elo ratings of a player after each tournament, from the oldest.")
            .WithDescription(
                "Not paged: the whole career is returned, to draw a chart. " +
                "Each point has the overall rating and the rating on the surface of the tournament, which is null on carpet or on an unknown surface. " +
                "With a surface (Hard, Clay or Grass), only the tournaments on it are returned. " +
                "The peak of /players/{id}/elo can be above every point: it is measured after each match, not after each tournament.")
            .ProducesValidationProblem();
    }

    private static async Task<Results<Ok<PlayerEloResponse>, NotFound>> GetElo(
        int id,
        PlayerEloService service,
        CancellationToken cancellationToken) =>
        await service.GetEloAsync(id, cancellationToken) is { } elo
            ? TypedResults.Ok(elo)
            : TypedResults.NotFound();

    private static async Task<Results<Ok<PlayerEloHistoryResponse>, NotFound>> GetHistory(
        int id,
        PlayerEloService service,
        CancellationToken cancellationToken,
        // Same surfaces as EloRatingEngine.RatedSurfaces: carpet has no rating.
        [AllowedValues(null, Surface.Hard, Surface.Clay, Surface.Grass, ErrorMessage = "The field {0} must be Hard, Clay or Grass.")]
        Surface? surface = null) =>
        await service.GetHistoryAsync(id, surface, cancellationToken) is { } history
            ? TypedResults.Ok(history)
            : TypedResults.NotFound();
}
