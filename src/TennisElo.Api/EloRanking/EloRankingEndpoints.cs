using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Api.Common;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.EloRanking;

public static class EloRankingEndpoints
{
    public static void MapEloRankingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/rankings/elo", GetRanking)
            .WithTags("Rankings")
            .WithSummary("Rank players by Elo rating, overall or on one surface, from the highest.")
            .WithDescription(
                "By default, only players who played in the 52 weeks before the latest tournament in the data are ranked. " +
                "The data is not live: see latestTournamentDate. " +
                "With a surface (Hard, Clay or Grass), the rating is the average of the overall rating and of the rating " +
                "on that surface, and players without a match on it are left out.")
            .ProducesValidationProblem();
    }

    private static async Task<Ok<EloRankingResponse>> GetRanking(
        EloRankingService service,
        CancellationToken cancellationToken,
        // Same surfaces as EloRatingEngine.RatedSurfaces: carpet has no rating.
        [AllowedValues(null, Surface.Hard, Surface.Clay, Surface.Grass, ErrorMessage = "The field {0} must be Hard, Clay or Grass.")]
        Surface? surface = null,
        bool includeInactive = false,
        [Range(1, Paging.MaxPage)] int page = 1,
        [Range(1, Paging.MaxPageSize)] int pageSize = Paging.DefaultPageSize) =>
        TypedResults.Ok(await service.GetRankingAsync(surface, includeInactive, page, pageSize, cancellationToken));
}
