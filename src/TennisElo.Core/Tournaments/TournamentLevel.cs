namespace TennisElo.Core.Tournaments;

/// <summary>Tournament category, with the matching code in the source data.</summary>
public enum TournamentLevel
{
    /// <summary>Code G.</summary>
    GrandSlam,

    /// <summary>Code M: Masters 1000 and their predecessors.</summary>
    Masters,

    /// <summary>Code A: other tour-level events.</summary>
    Tour,

    /// <summary>Code F: season-ending events.</summary>
    Finals,

    /// <summary>Code D. In the source, each tie between two countries is a separate tournament.</summary>
    DavisCup,

    /// <summary>Code O since 2024, code A before: the import corrects the earlier editions.</summary>
    Olympics,

    /// <summary>Code C: ATP Challenger Tour, the level below the main tour.</summary>
    Challenger
}
