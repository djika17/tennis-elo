using System.Globalization;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Infrastructure.Import;

/// <summary>
/// Translates the codes of the source files. An unknown match or tournament code is an error,
/// so that a change in the source is noticed instead of being silently ignored.
/// </summary>
internal static class SourceCodes
{
    private const int MinHeightCm = 140;
    private const int MaxHeightCm = 230;

    public static Surface? ParseSurface(string code) => code switch
    {
        "" => null,
        "Hard" => Surface.Hard,
        "Clay" => Surface.Clay,
        "Grass" => Surface.Grass,
        "Carpet" => Surface.Carpet,
        _ => throw new FormatException($"Unknown surface '{code}'.")
    };

    /// <summary>
    /// The source uses the code O for the Olympics only since 2024. Earlier editions have the code A,
    /// so they are recognised by their name, such as "Rio Olympics".
    /// </summary>
    public static TournamentLevel ParseLevel(string code, string tournamentName) => code switch
    {
        "A" when tournamentName.EndsWith(" Olympics", StringComparison.Ordinal) => TournamentLevel.Olympics,
        "G" => TournamentLevel.GrandSlam,
        "M" => TournamentLevel.Masters,
        "A" => TournamentLevel.Tour,
        "F" => TournamentLevel.Finals,
        "D" => TournamentLevel.DavisCup,
        "O" => TournamentLevel.Olympics,
        "C" => TournamentLevel.Challenger,
        _ => throw new FormatException($"Unknown tournament level '{code}'.")
    };

    public static Round ParseRound(string code) => code switch
    {
        "Q1" => Round.QualifyingRound1,
        "Q2" => Round.QualifyingRound2,
        "Q3" => Round.QualifyingRound3,
        "ER" => Round.EarlyRound,
        "RR" => Round.RoundRobin,
        "R128" => Round.RoundOf128,
        "R64" => Round.RoundOf64,
        "R32" => Round.RoundOf32,
        "R16" => Round.RoundOf16,
        "QF" => Round.QuarterFinal,
        "SF" => Round.SemiFinal,
        "BR" => Round.BronzeMedalMatch,
        "F" => Round.Final,
        _ => throw new FormatException($"Unknown round '{code}'.")
    };

    /// <summary>The first four characters of a tournament id are always the season, as in "2019-M020".</summary>
    public static int ParseSeason(string tournamentId) =>
        tournamentId.Length > 4
        && tournamentId[4] == '-'
        && int.TryParse(tournamentId.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var season)
            ? season
            : throw new FormatException($"Invalid tournament id '{tournamentId}'.");

    public static DateOnly ParseTournamentDate(string value) =>
        ParseDate(value) ?? throw new FormatException($"Invalid tournament date '{value}'.");

    /// <summary>Returns null for missing or incomplete dates such as "19500000".</summary>
    public static DateOnly? ParseDate(string value) =>
        DateOnly.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    public static Hand? ParseHand(string code) => code switch
    {
        "R" => Hand.Right,
        "L" => Hand.Left,
        "A" => Hand.Ambidextrous,
        _ => null
    };

    /// <summary>Returns null for typing errors of the source, such as 3 or 71 cm.</summary>
    public static int? ParseHeight(int? height) => height is >= MinHeightCm and <= MaxHeightCm ? height : null;

    public static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
