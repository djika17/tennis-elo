using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.WinProbability;

public static class WinProbabilityEndpoints
{
    public static void MapWinProbabilityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/players/{playerId:int}/win-probability/{opponentId:int}", GetWinProbability)
            .WithTags("Players")
            .WithSummary("Estimate the probability that a player beats another one, from their latest Elo ratings.")
            .WithDescription(
                "With a surface (Hard, Clay or Grass), the overall and surface ratings count for half each. " +
                "If a player has no match on the surface, only the overall ratings are used: see usesSurfaceRatings. " +
                "The data is not live, and a retired player is rated as in their last matches: see isActive.");
    }

    private static async Task<Results<Ok<WinProbabilityResponse>, NotFound, ValidationProblem>> GetWinProbability(
        int playerId,
        int opponentId,
        WinProbabilityService service,
        CancellationToken cancellationToken,
        // Same surfaces as EloRatingEngine.RatedSurfaces: carpet has no rating.
        [AllowedValues(null, Surface.Hard, Surface.Clay, Surface.Grass, ErrorMessage = "The field {0} must be Hard, Clay or Grass.")]
        Surface? surface = null,
        [AllowedValues(3, 5, ErrorMessage = "The field {0} must be 3 or 5.")] int bestOf = 3)
    {
        if (playerId == opponentId)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(opponentId)] = ["The two players must be different."]
            });
        }

        return await service.GetWinProbabilityAsync(playerId, opponentId, surface, bestOf, cancellationToken) is { } result
            ? TypedResults.Ok(result)
            : TypedResults.NotFound();
    }
}
