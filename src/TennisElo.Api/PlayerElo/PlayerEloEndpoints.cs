using Microsoft.AspNetCore.Http.HttpResults;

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
    }

    private static async Task<Results<Ok<PlayerEloResponse>, NotFound>> GetElo(
        int id,
        PlayerEloService service,
        CancellationToken cancellationToken) =>
        await service.GetEloAsync(id, cancellationToken) is { } elo
            ? TypedResults.Ok(elo)
            : TypedResults.NotFound();
}
