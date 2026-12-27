using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using TennisElo.Api.Common;

namespace TennisElo.Api.EloRanking;

public static class EloRankingEndpoints
{
    public static void MapEloRankingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/rankings/elo", GetRanking)
            .WithTags("Rankings")
            .WithSummary("Rank players by overall Elo rating, from the highest.")
            .WithDescription(
                "By default, only players who played in the 52 weeks before the latest tournament in the data are ranked. " +
                "The data is not live: see latestTournamentDate.")
            .ProducesValidationProblem();
    }

    private static async Task<Ok<EloRankingResponse>> GetRanking(
        EloRankingService service,
        CancellationToken cancellationToken,
        bool includeInactive = false,
        [Range(1, Paging.MaxPage)] int page = 1,
        [Range(1, Paging.MaxPageSize)] int pageSize = Paging.DefaultPageSize) =>
        TypedResults.Ok(await service.GetRankingAsync(includeInactive, page, pageSize, cancellationToken));
}
