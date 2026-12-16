# TennisElo

[![CI](https://github.com/djika17/tennis-elo/actions/workflows/ci.yml/badge.svg)](https://github.com/djika17/tennis-elo/actions/workflows/ci.yml)

API REST de statistiques de tennis, écrite en C# / .NET 10 : joueurs, tournois, matchs, face-à-face et classement Elo global et par surface.

> **État : en construction.** La structure, la base de développement et la CI sont en place ; les fonctionnalités arrivent. Voir la [feuille de route](docs/PLAN.md).

## Démarrer

Prérequis : SDK .NET 10 et Docker.

```
cp .env.example .env        # puis choisir un mot de passe
docker compose up -d        # lance PostgreSQL
dotnet build
dotnet test
dotnet run --project src/TennisElo.Api
```

## Structure

| Projet | Rôle |
| --- | --- |
| `src/TennisElo.Api` | Endpoints HTTP et configuration |
| `src/TennisElo.Core` | Domaine et logique métier, sans dépendance |
| `src/TennisElo.Infrastructure` | Accès à PostgreSQL et import des CSV (à venir) |
| `tests/TennisElo.Core.Tests` | Tests unitaires |
| `tests/TennisElo.Api.IntegrationTests` | Tests d'intégration |

## Sources

- **Données :** historiques de matchs de Jeff Sackmann ([tennis_atp](https://github.com/JeffSackmann/tennis_atp), [tennis_wta](https://github.com/JeffSackmann/tennis_wta)). Elles ont leur propre licence et ne sont pas redistribuées ici.
- **Méthode Elo :** inspirée de celle documentée par [Tennis Abstract](https://www.tennisabstract.com/). Ce projet en est une réimplémentation.

## Licence

Code sous licence [MIT](LICENSE). Elle ne couvre pas les données.
