using Microsoft.AspNetCore.Http.HttpResults;

namespace TennisElo.Api.PlayerStats;

public static class PlayerStatsEndpoints
{
    public static void MapPlayerStatsEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/players/{id:int}/stats", GetStats)
            .WithTags("Players")
            .WithSummary("Get the wins, losses and win rate of a player, in total, by surface and by season.")
            .WithDescription("Walkovers and abandoned matches are not counted. Win rates go from 0 to 1. " +
                "Only the main draws of the main tour are counted, unless includeChallengers is true: it adds Challenger tournaments and qualifying matches.");
    }

    private static async Task<Results<Ok<PlayerStatsResponse>, NotFound>> GetStats(
        int id,
        PlayerStatsService service,
        CancellationToken cancellationToken,
        bool includeChallengers = false) =>
        await service.GetStatsAsync(id, includeChallengers, cancellationToken) is { } stats
            ? TypedResults.Ok(stats)
            : TypedResults.NotFound();
}
