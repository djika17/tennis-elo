using TennisElo.Core.Tournaments;

namespace TennisElo.Api.Tournaments;

/// <summary>One yearly edition of a tournament. The season can differ from the year of the start date.</summary>
public record TournamentResponse(
    string Id,
    string Name,
    int Season,
    Surface? Surface,
    TournamentLevel Level,
    DateOnly StartDate,
    int? DrawSize);
