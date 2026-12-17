using TennisElo.Core.Statistics;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.PlayerStats;

public record PlayerStatsResponse(
    int PlayerId,
    string? FirstName,
    string? LastName,
    WinLossRecord Total,
    IReadOnlyList<SurfaceStatsResponse> Surfaces,
    IReadOnlyList<SeasonStatsResponse> Seasons);

/// <summary>Record on one surface. The surface is null when the source does not know it.</summary>
public record SurfaceStatsResponse(Surface? Surface, WinLossRecord Record);

public record SeasonStatsResponse(int Season, WinLossRecord Record, IReadOnlyList<SurfaceStatsResponse> Surfaces);
