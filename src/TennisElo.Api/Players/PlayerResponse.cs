using TennisElo.Core.Players;

namespace TennisElo.Api.Players;

public record PlayerResponse(
    int Id,
    string? FirstName,
    string? LastName,
    Hand? Hand,
    DateOnly? BirthDate,
    string? CountryCode,
    int? HeightCm);
