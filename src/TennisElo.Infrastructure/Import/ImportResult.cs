namespace TennisElo.Infrastructure.Import;

public record ImportResult(
    EntityCounts Players,
    EntityCounts Tournaments,
    EntityCounts Matches,
    int SkippedMatches);

public record EntityCounts(int Added, int Updated);
