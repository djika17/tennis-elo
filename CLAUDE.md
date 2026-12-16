# CLAUDE.md — TennisElo

Ce fichier est lu au début de chaque session Claude Code. Il décrit le projet et les règles de travail. En cas de doute, il prime sur les habitudes par défaut. L'avancement et les décisions sont suivis dans `docs/PLAN.md`.

## Projet

API REST de statistiques de tennis (priorité ATP, puis WTA), écrite en C# / .NET.
Objectif : projet de portfolio pour candidater en développement backend .NET. Le code doit donc être **simple, propre, testé, expliqué et déployable**, pas ambitieux.

Fonctionnalités visées :
1. Consulter joueurs, tournois et matchs (filtres, pagination).
2. Comparer deux joueurs (face-à-face, résultats par surface).
3. Classement Elo recalculé match après match, global puis par surface (dur, terre, gazon).
4. Statistiques agrégées (taux de victoire par surface et par année).
5. Plus tard : probabilité de victoire entre deux joueurs, avec un test sur l'historique pour vérifier la calibration.

Source des données : historiques de matchs en CSV compilés par Jeff Sackmann (licence CC BY-NC-SA 4.0), téléchargés depuis le miroir `Aneeshers/tennis-sackmann-archive` car ses dépôts `tennis_atp` et `tennis_wta` ne sont plus accessibles. La méthode Elo s'inspire de celle documentée sur Tennis Abstract : toujours la citer comme source dans le README et dans les commentaires pertinents. Ce projet est une réimplémentation assumée, pas une invention.

## Pile technique

- .NET dernière version LTS, ASP.NET Core Web API, C# avec `Nullable` activé.
- Entity Framework Core + PostgreSQL (Npgsql), migrations EF Core.
- PostgreSQL lancé via Docker Compose.
- Tests : xUnit ; tests d'intégration avec Testcontainers (vraie base PostgreSQL).
- Logs structurés : Serilog. Documentation de l'API : OpenAPI / Swagger.
- CI : GitHub Actions (build + tests à chaque push et pull request).
- Import des CSV : CsvHelper, dans une tâche séparée de l'API, idempotente (relancer l'import ne doit pas dupliquer les données).

## Structure (adapter les noms si la solution diffère)

```
src/
  TennisElo.Api/             endpoints, DTOs, configuration, middleware
  TennisElo.Core/            modèles du domaine et logique métier pure (Elo, statistiques)
  TennisElo.Infrastructure/  EF Core, migrations, import des CSV
tests/
  TennisElo.Core.Tests/              tests unitaires (surtout Elo)
  TennisElo.Api.IntegrationTests/    tests d'intégration
docs/
  PLAN.md                    feuille de route, état d'avancement, décisions
data/                        CSV téléchargés — NON versionné (voir .gitignore)
```

Règles d'architecture :
- `Core` ne dépend d'aucun autre projet ni d'aucun framework de persistance.
- Aucune logique métier dans les endpoints : ils valident, appellent un service, renvoient un DTO.
- Pas de microservices, pas de Kubernetes, pas de sur-ingénierie. Chaque choix doit pouvoir se justifier en deux phrases.
- Erreurs renvoyées au format `ProblemDetails`. Pagination sur toute liste.

## Façon de travailler

- **Une branche par tâche** (`feature/import-csv`, `feature/elo`…). Ne jamais committer directement sur `main`.
- **Planifier avant de coder** : pour toute fonctionnalité non triviale, proposer d'abord un plan court (fichiers touchés, approche) et attendre ma validation.
- **Petites étapes** : une tâche = une petite pull request lisible. Commits en anglais, clairs (« Add Player entity and migration »).
- **Tests avec le code** : toute logique métier est livrée avec ses tests. Pour l'Elo, couvrir au minimum : nouveau joueur, changement de surface, match abandonné ou forfait.
- **Avant de dire qu'une tâche est terminée** : lancer `dotnet build` et `dotnet test`, et donner le résultat réel.
- **Expliquer** : dans la description de chaque pull request, résumer en quelques phrases les choix non triviaux et leurs alternatives. Je relis chaque diff et je dois pouvoir expliquer chaque choix en entretien.
- **Demander avant** : d'ajouter un paquet NuGet, de modifier le schéma de base déjà migré, de faire un refactoring large, ou de changer la structure des projets.
- **Ne jamais** : committer les CSV de données, un mot de passe, une clé ou une chaîne de connexion. Les secrets passent par les user-secrets .NET ou des variables d'environnement.
- Code, identifiants, commits et messages d'API en **anglais** ; documentation et échanges avec moi en **français**.
- Ne pas inventer : si une information (licence, méthode, comportement d'une bibliothèque) est incertaine, le dire et proposer de la vérifier.

## Commandes utiles

```
dotnet build
dotnet test
docker compose up -d        # lance PostgreSQL
dotnet run --project src/TennisElo.Api
```
