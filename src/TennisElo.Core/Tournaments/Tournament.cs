namespace TennisElo.Core.Tournaments;

/// <summary>One yearly edition of a tournament, for example Rome 2026.</summary>
public class Tournament
{
    /// <summary>Tournament id from Jeff Sackmann's dataset (tourney_id), for example "2026-520".</summary>
    public required string Id { get; init; }

    public required string Name { get; set; }

    /// <summary>
    /// Year of the season. It can differ from the year of <see cref="StartDate"/>:
    /// Brisbane 2019 started on 31 December 2018.
    /// </summary>
    public required int Season { get; init; }

    /// <summary>Null when unknown: such matches only count towards the overall Elo rating.</summary>
    public Surface? Surface { get; set; }

    public required TournamentLevel Level { get; set; }

    /// <summary>Start of the event. The source does not provide the date of each match.</summary>
    public required DateOnly StartDate { get; set; }

    public int? DrawSize { get; set; }
}
