using TennisElo.Api.Common;
using TennisElo.Api.EloRanking;
using TennisElo.Api.Matches;
using TennisElo.Core.Matches;
using TennisElo.Infrastructure.Elo;
using TennisElo.Infrastructure.Import;

namespace TennisElo.Api.IntegrationTests;

/// <summary>Follows the data through the same steps as in real use: CSV files, import, Elo ratings, API.</summary>
public class EndToEndTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    // Invented data, in the format of the source.
    private const string Players = """
        player_id,name_first,name_last,hand,dob,ioc,height,wikidata_id
        1,Alex,Martin,R,19900115,FRA,185,
        2,Sam,Lopez,L,19920320,ESP,180,
        """;

    private const string Matches = """
        tourney_id,tourney_name,surface,draw_size,tourney_level,tourney_date,match_num,winner_id,loser_id,score,best_of,round,minutes,winner_rank,loser_rank
        2020-1,Clay Open,Clay,32,A,20200106,300,1,2,6-4 6-3,3,F,80,10,12
        2020-2,Grass Open,Grass,32,A,20200113,300,2,1,W/O,3,F,,12,10
        """;

    [Fact]
    public async Task ImportedFiles_AreServedByTheApi()
    {
        await ImportAsync();

        var ranking = await GetAsync<EloRankingResponse>("/rankings/elo");
        var clayRanking = await GetAsync<EloRankingResponse>("/rankings/elo?surface=Clay");
        var grassRanking = await GetAsync<EloRankingResponse>("/rankings/elo?surface=Grass");
        var matches = await GetAsync<PagedResponse<MatchResponse>>("/matches?playerId=1");

        // The walkover is listed with the matches, but does not change the ratings.
        Assert.Equal([("Martin", 1265.7, 1), ("Lopez", 1134.3, 1)], ranking.Items.Select(p => (p.LastName, p.Rating, p.MatchesPlayed)));
        Assert.Equal(["Martin", "Lopez"], clayRanking.Items.Select(p => p.LastName));
        Assert.Empty(grassRanking.Items);
        Assert.Equal(
            [("Grass Open", MatchOutcome.Walkover), ("Clay Open", MatchOutcome.Completed)],
            matches.Items.Select(m => (m.Tournament.Name, m.Outcome)));
    }

    private async Task ImportAsync()
    {
        var directory = Directory.CreateTempSubdirectory("tennis-elo-").FullName;
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory, "atp_players.csv"), Players);
            await File.WriteAllTextAsync(Path.Combine(directory, "atp_matches_2020.csv"), Matches);

            await using var context = Database.CreateContext();
            await new AtpImporter(context).ImportAsync(directory);
            await new EloRatingUpdater(context).UpdateAsync();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
