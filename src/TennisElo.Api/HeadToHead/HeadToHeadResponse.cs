using TennisElo.Core.Tournaments;

namespace TennisElo.Api.HeadToHead;

public record HeadToHeadResponse(
    HeadToHeadPlayerResponse Player,
    HeadToHeadPlayerResponse Opponent,
    IReadOnlyList<HeadToHeadSurfaceResponse> Surfaces);

public record HeadToHeadPlayerResponse(int Id, string? FirstName, string? LastName, int Wins);

/// <summary>Wins on one surface. The surface is null when the source does not know it.</summary>
public record HeadToHeadSurfaceResponse(Surface? Surface, int PlayerWins, int OpponentWins);
