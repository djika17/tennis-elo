using Microsoft.AspNetCore.Http.HttpResults;

namespace TennisElo.Api.HeadToHead;

public static class HeadToHeadEndpoints
{
    public static void MapHeadToHeadEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/players/{playerId:int}/head-to-head/{opponentId:int}", GetHeadToHead)
            .WithTags("Players")
            .WithSummary("Compare the wins of two players against each other, in total and by surface.")
            .WithDescription("Walkovers and abandoned matches are not counted.");
    }

    private static async Task<Results<Ok<HeadToHeadResponse>, NotFound, ValidationProblem>> GetHeadToHead(
        int playerId,
        int opponentId,
        HeadToHeadService service,
        CancellationToken cancellationToken)
    {
        if (playerId == opponentId)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(opponentId)] = ["The two players must be different."]
            });
        }

        return await service.GetHeadToHeadAsync(playerId, opponentId, cancellationToken) is { } headToHead
            ? TypedResults.Ok(headToHead)
            : TypedResults.NotFound();
    }
}
