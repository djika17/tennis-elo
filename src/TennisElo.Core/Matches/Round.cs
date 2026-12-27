namespace TennisElo.Core.Matches;

/// <summary>
/// Round of a match, with the matching code in the source data. Declared in playing order:
/// the Elo computation sorts matches by this order.
/// </summary>
public enum Round
{
    /// <summary>Code Q1. Qualifying matches decide who enters the main draw of a tournament.</summary>
    QualifyingRound1,

    /// <summary>Code Q2.</summary>
    QualifyingRound2,

    /// <summary>Code Q3.</summary>
    QualifyingRound3,

    /// <summary>Code ER.</summary>
    EarlyRound,

    /// <summary>Code RR.</summary>
    RoundRobin,

    /// <summary>Code R128.</summary>
    RoundOf128,

    /// <summary>Code R64.</summary>
    RoundOf64,

    /// <summary>Code R32.</summary>
    RoundOf32,

    /// <summary>Code R16.</summary>
    RoundOf16,

    /// <summary>Code QF.</summary>
    QuarterFinal,

    /// <summary>Code SF.</summary>
    SemiFinal,

    /// <summary>Code BR.</summary>
    BronzeMedalMatch,

    /// <summary>Code F.</summary>
    Final
}
