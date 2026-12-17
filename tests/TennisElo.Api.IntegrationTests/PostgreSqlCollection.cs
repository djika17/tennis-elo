namespace TennisElo.Api.IntegrationTests;

/// <summary>Shares one container between test classes, which then run one after the other.</summary>
[CollectionDefinition(Name)]
public class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "PostgreSQL";
}
