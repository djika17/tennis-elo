using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Importer;

/// <summary>Prints how good the win probabilities are on past matches. Only reads the database.</summary>
internal static class CalibrationReport
{
    // The settings are chosen on the first period and judged on the second one, which they have never seen.
    private const int FirstSeason = 2013;
    private const int FirstControlSeason = 2020;

    public static async Task PrintAsync(TennisEloDbContext context)
    {
        var matches = await context.Matches
            .AsNoTrackingWithIdentityResolution()
            .Include(m => m.Tournament)
            .ToListAsync();

        var pastMatches = PredictionBacktest.Replay(matches, FirstSeason);
        if (pastMatches.Count == 0)
        {
            Console.WriteLine("No match to check: run the import first.");
            return;
        }

        var tuning = pastMatches.Where(m => m.Season < FirstControlSeason).ToList();
        var control = pastMatches.Where(m => m.Season >= FirstControlSeason).ToList();
        var model = WinProbabilityModel.Default;
        var withoutScale = model with { BestOfThreeScale = 1 };

        Console.WriteLine($"Main tour matches: {tuning.Count} for tuning ({FirstSeason}-{FirstControlSeason - 1}), {control.Count} for control (from {FirstControlSeason})");

        Console.WriteLine();
        Console.WriteLine("Surface weight, Brier score (the lower the better)");
        foreach (var percent in Enumerable.Range(0, 11).Select(i => i * 10))
        {
            PrintScores($"{percent,4} %", tuning, control, model with { SurfaceWeight = percent / 100.0 });
        }

        Console.WriteLine();
        Console.WriteLine("Best-of-three scale, best-of-three matches only");
        var shortTuning = tuning.Where(m => m.BestOf == 3).ToList();
        var shortControl = control.Where(m => m.BestOf == 3).ToList();
        foreach (var scale in Enumerable.Range(6, 6).Select(i => i / 10.0))
        {
            PrintScores($"{scale,6:F1}", shortTuning, shortControl, model with { BestOfThreeScale = scale });
        }

        PrintCalibration("Best of three, without the scale", shortControl, withoutScale);
        PrintCalibration("Best of three", shortControl, model);
        PrintCalibration("Best of five", control.Where(m => m.BestOf == 5), model);
    }

    private static void PrintScores(
        string label,
        IReadOnlyCollection<PastMatch> tuning,
        IReadOnlyCollection<PastMatch> control,
        WinProbabilityModel model)
    {
        if (tuning.Count == 0 || control.Count == 0)
        {
            return;
        }

        var tuned = PredictionBacktest.Score(tuning, model);
        var controlled = PredictionBacktest.Score(control, model);
        Console.WriteLine($"{label}   tuning {tuned.Brier:F4}   control {controlled.Brier:F4}   favourite wins {controlled.Accuracy:P1}");
    }

    private static void PrintCalibration(string title, IEnumerable<PastMatch> matches, WinProbabilityModel model)
    {
        Console.WriteLine();
        Console.WriteLine($"{title}, control period: predicted and actual wins of the favourite");
        foreach (var group in PredictionBacktest.Calibrate(matches, model))
        {
            Console.WriteLine($"{group.Matches,6} matches   predicted {group.Predicted:P1}   actual {group.Actual:P1}");
        }
    }
}
