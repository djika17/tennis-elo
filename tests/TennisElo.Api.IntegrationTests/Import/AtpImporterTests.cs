using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Import;

namespace TennisElo.Api.IntegrationTests.Import;

[Collection(PostgreSqlCollection.Name)]
public sealed class AtpImporterTests(PostgreSqlFixture database) : IAsyncLifetime
{
    // Invented data, in the format of the source.
    private const string Players = """
        player_id,name_first,name_last,hand,dob,ioc,height,wikidata_id
        1,Alex,Martin,R,19900115,FRA,185,
        2,Sam,Lopez,U,19920000,ESP,15,
        3,Never,Played,L,19950101,USA,180,
        199999,U,Unknown,U,,,,
        """;

    private const string MatchHeader =
        "tourney_id,tourney_name,surface,draw_size,tourney_level,tourney_date,match_num,winner_id,loser_id,score,best_of,round,minutes,winner_rank,loser_rank";

    private const string Final = "2020-1,Test Open,Clay,32,A,20191230,300,1,2,6-4 2-1 RET,3,F,55,10,";
    private const string SemiFinal = "2020-1,Test Open,Clay,32,A,20191230,299,2,1,6-4 6-3,3,SF,,,";
    private const string UnknownPlayerMatch = "2020-1,Test Open,Clay,32,A,20191230,298,1,199999,6-4 6-3,3,SF,,,";

    private readonly string _directory = Directory.CreateTempSubdirectory("tennis-elo-").FullName;

    public Task InitializeAsync() => database.ClearAsync();

    public Task DisposeAsync()
    {
        Directory.Delete(_directory, recursive: true);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ImportAsync_ValidFiles_StoresConvertedData()
    {
        WriteFiles(Final, SemiFinal, UnknownPlayerMatch);

        var result = await ImportAsync();

        Assert.Equal(new ImportResult(new(2, 0), new(1, 0), new(2, 0), 1), result);

        await using var context = database.CreateContext();
        var match = await context.Matches.Include(m => m.Tournament).Include(m => m.Loser).SingleAsync(m => m.MatchNumber == 300);
        Assert.Equal(Round.Final, match.Round);
        Assert.Equal(MatchOutcome.Retired, match.Outcome);
        Assert.Equal((1, 0), (match.WinnerSets, match.LoserSets));
        Assert.Equal(10, match.WinnerRank);
        Assert.Null(match.LoserRank);
        Assert.Equal(Surface.Clay, match.Tournament!.Surface);
        Assert.Equal(new DateOnly(2019, 12, 30), match.Tournament.StartDate);
        Assert.Equal(2020, match.Tournament.Season);

        // Incomplete birth date, unknown hand and impossible height are stored as missing.
        Assert.Equal("Lopez", match.Loser!.LastName);
        Assert.Null(match.Loser.BirthDate);
        Assert.Null(match.Loser.Hand);
        Assert.Null(match.Loser.HeightCm);
    }

    [Fact]
    public async Task ImportAsync_SamePlayerOnBothSides_IsSkipped()
    {
        WriteFiles(Final, SemiFinal.Replace(",2,1,6-4 6-3", ",2,2,6-4 6-3"));

        var result = await ImportAsync();

        Assert.Equal((1, 1), (result.Matches.Added, result.SkippedMatches));
    }

    [Fact]
    public async Task ImportAsync_RunTwice_DoesNotChangeAnything()
    {
        WriteFiles(Final, SemiFinal);
        await ImportAsync();

        var second = await ImportAsync();

        Assert.Equal(new ImportResult(new(0, 0), new(0, 0), new(0, 0), 0), second);
        await using var context = database.CreateContext();
        Assert.Equal(2, await context.Players.CountAsync());
        Assert.Equal(1, await context.Tournaments.CountAsync());
        Assert.Equal(2, await context.Matches.CountAsync());
    }

    [Fact]
    public async Task ImportAsync_CorrectedRow_UpdatesExistingMatch()
    {
        WriteFiles(Final, SemiFinal);
        await ImportAsync();
        WriteFiles(Final.Replace("6-4 2-1 RET", "6-4 6-1"), SemiFinal);

        var second = await ImportAsync();

        Assert.Equal(new EntityCounts(0, 1), second.Matches);
        await using var context = database.CreateContext();
        var match = await context.Matches.SingleAsync(m => m.MatchNumber == 300);
        Assert.Equal(MatchOutcome.Completed, match.Outcome);
        Assert.Equal(2, match.WinnerSets);
    }

    [Fact]
    public async Task ImportAsync_UnknownCode_FailsWithoutSavingTheFile()
    {
        WriteFiles(Final, SemiFinal.Replace("Clay", "Ice"));

        var exception = await Assert.ThrowsAsync<ImportException>(ImportAsync);

        Assert.Equal("atp_matches_2020.csv, line 3: Unknown surface 'Ice'.", exception.Message);
        await using var context = database.CreateContext();
        Assert.False(await context.Matches.AnyAsync());
        Assert.False(await context.Players.AnyAsync());
    }

    [Theory]
    [InlineData("Rio Olympics", "A", TournamentLevel.Olympics)]   // old editions have the code of other tournaments
    [InlineData("Paris Olympics", "O", TournamentLevel.Olympics)]
    [InlineData("Test Open", "A", TournamentLevel.Tour)]
    public async Task ImportAsync_TournamentLevel_RecognisesOlympics(string name, string code, TournamentLevel expected)
    {
        WriteFiles(Final.Replace("Test Open", name).Replace(",32,A,", $",32,{code},"));

        await ImportAsync();

        await using var context = database.CreateContext();
        Assert.Equal(expected, (await context.Tournaments.SingleAsync()).Level);
    }

    [Fact]
    public async Task ImportAsync_QualifyingAndChallengerFile_IsImported()
    {
        WriteFiles(Final);
        File.WriteAllLines(
            Path.Combine(_directory, "atp_matches_qual_chall_2020.csv"),
            [
                MatchHeader,
                "2020-1,Test Open,Clay,32,A,20191230,100,1,2,6-4 6-3,3,Q1,,,", // same tournament as the final
                "2020-1,Test Open,Clay,32,A,20191230,101,1,2,6-4 6-3,3,Q2,,,",
                "2020-1,Test Open,Clay,32,A,20191230,102,1,2,6-4 6-3,3,Q3,,,",
                "2020-9,Small Challenger,Hard,32,C,20200106,1,2,1,6-4 6-3,3,F,,,"
            ]);

        var result = await ImportAsync();

        Assert.Equal(new ImportResult(new(2, 0), new(2, 0), new(5, 0), 0), result);
        await using var context = database.CreateContext();
        Assert.Equal(TournamentLevel.Challenger, (await context.Tournaments.SingleAsync(t => t.Id == "2020-9")).Level);
        Assert.Equal(
            [Round.QualifyingRound1, Round.QualifyingRound2, Round.QualifyingRound3, Round.Final],
            await context.Matches.Where(m => m.TournamentId == "2020-1").OrderBy(m => m.MatchNumber).Select(m => m.Round).ToListAsync());
    }

    [Fact]
    public async Task ImportAsync_InvalidTournamentId_Fails()
    {
        WriteFiles(Final.Replace("2020-1", "Open"));

        var exception = await Assert.ThrowsAsync<ImportException>(ImportAsync);

        Assert.Equal("atp_matches_2020.csv, line 2: Invalid tournament id 'Open'.", exception.Message);
    }

    private async Task<ImportResult> ImportAsync()
    {
        await using var context = database.CreateContext();
        return await new AtpImporter(context).ImportAsync(_directory);
    }

    private void WriteFiles(params string[] matches)
    {
        File.WriteAllText(Path.Combine(_directory, "atp_players.csv"), Players);
        File.WriteAllLines(Path.Combine(_directory, "atp_matches_2020.csv"), [MatchHeader, .. matches]);
        // Must be ignored by the import.
        File.WriteAllText(Path.Combine(_directory, "atp_matches_doubles_2020.csv"), "not,a,singles,file");
    }
}
