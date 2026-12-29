# TennisElo

[![CI](https://github.com/djika17/tennis-elo/actions/workflows/ci.yml/badge.svg)](https://github.com/djika17/tennis-elo/actions/workflows/ci.yml)

API REST de statistiques de tennis, écrite en C# / .NET 10 : joueurs, tournois, matchs, face-à-face et classement Elo global et par surface.

**Essayer l'API en ligne : <https://tennis-elo-viv4.onrender.com>**

L'hébergement gratuit s'endort après 15 minutes sans visite. La première page peut alors mettre de 15 secondes à une minute à s'afficher ; les suivantes sont rapides.

Les données couvrent 439 746 matchs ATP en simple, de 1968 à juin 2026.

**Sommaire :** [Démarrer](#démarrer) · [Utiliser l'API](#utiliser-lapi) · [Architecture](#architecture) · [Choix techniques](#choix-techniques) · [Les notes Elo](#les-notes-elo) · [Sources](#sources)

## Démarrer

Prérequis : Docker et Git.

```
cp .env.example .env        # puis choisir un mot de passe
docker compose up -d        # base, tables, puis API
```

L'API s'essaie dans le navigateur sur <http://localhost:8080/swagger>. La base est vide au départ. Au premier démarrage, le service `migrations` affiche une erreur sur `__EFMigrationsHistory` : c'est normal, il cherche cette table avant de la créer.

### Importer les données

Les CSV ne sont pas versionnés. Depuis la racine du dépôt, les télécharger puis remplir la base :

```
git clone https://github.com/Aneeshers/tennis-sackmann-archive data/sackmann-archive
git -C data/sackmann-archive checkout 8373358
docker compose run --rm importer
```

L'import se lance à la main, pas à chaque démarrage de l'API. Il peut être relancé sans créer de doublon. Il charge 439 746 matchs ATP en simple, de 1968 à 2026 : 199 299 du circuit principal, et 240 447 de challengers et de qualifications (depuis 1978). Il ignore 114 lignes de la source : 110 avec un joueur inconnu et 4 où un joueur est inscrit contre lui-même.

### Mettre à jour

Après une mise à jour du code, reconstruire les images. Les nouvelles migrations s'appliquent avant le démarrage de l'API :

```
docker compose --profile import build
docker compose up -d
```

### Développer

Prérequis : SDK .NET 10 et Docker. Seule la base tourne alors dans Docker :

```
docker compose up -d db
dotnet build
dotnet test
```

Enregistrer la chaîne de connexion dans les user-secrets .NET, avec les valeurs de `.env`, puis créer les tables et lancer l'API :

```
dotnet user-secrets set "ConnectionStrings:TennisElo" "Host=localhost;Port=5432;Database=tennis_elo;Username=tennis;Password=<mot de passe>" --project src/TennisElo.Api
dotnet tool restore
dotnet ef database update --project src/TennisElo.Infrastructure --startup-project src/TennisElo.Api
dotnet run --project src/TennisElo.Api
```

L'import se lance aussi sans Docker : `dotnet run --project src/TennisElo.Importer -- data/sackmann-archive/atp`.

### Mettre en ligne

L'API est prévue pour [Render](https://render.com), décrite dans `render.yaml`, et la base pour [Neon](https://neon.com). Les deux ont une offre gratuite.

1. Créer un projet Neon à Francfort et noter sa chaîne de connexion directe (sans `-pooler`), au format .NET : `Host=…;Database=…;Username=…;Password=…;SSL Mode=VerifyFull`.
2. Depuis un PC, la placer dans la variable d'environnement `ConnectionStrings__TennisElo`, puis créer les tables et importer les données :

   ```
   dotnet ef database update --project src/TennisElo.Infrastructure --startup-project src/TennisElo.Api
   dotnet run --project src/TennisElo.Importer -- data/sackmann-archive/atp
   ```

3. Sur Render, créer un *Blueprint* à partir du dépôt et saisir la même chaîne de connexion.

Render déploie ensuite chaque changement de `main`, si la CI est verte. Il n'applique pas les migrations : relancer la première commande **avant** de fusionner un changement de schéma.

## Utiliser l'API

La page `/swagger` liste les endpoints et permet de les essayer.

| Endpoint | Résultat |
| --- | --- |
| `GET /players?search=federer` | Joueurs, avec recherche par nom |
| `GET /players/103819` | Un joueur |
| `GET /players/103819/stats` | Victoires, défaites et taux de victoire (de 0 à 1), au total, par surface et par saison |
| `GET /players/103819/stats?includeChallengers=true` | Les mêmes, avec les challengers et les qualifications |
| `GET /players/103819/elo` | Notes Elo et sommets de carrière, au global et par surface |
| `GET /players/103819/elo/history` | Notes Elo après chaque tournoi, du plus ancien au plus récent |
| `GET /players/103819/elo/history?surface=Grass` | Les mêmes, pour les tournois d'une surface : `Hard`, `Clay` ou `Grass` |
| `GET /players/103819/head-to-head/104745` | Face-à-face entre deux joueurs, au total et par surface |
| `GET /players/206173/win-probability/207989?surface=Clay&bestOf=5` | Probabilité de victoire entre deux joueurs ; surface facultative, 3 sets par défaut |
| `GET /rankings/elo` | Classement Elo global des joueurs actifs |
| `GET /rankings/elo?includeInactive=true` | Le même, avec tous les joueurs depuis 1968 |
| `GET /rankings/elo?surface=Clay` | Classement sur une surface : `Hard`, `Clay` ou `Grass` |
| `GET /tournaments?search=roland&season=2025` | Éditions de tournois, par nom et par saison |
| `GET /tournaments?season=2025&level=GrandSlam` | Par catégorie : `GrandSlam`, `Masters`, `Tour`, `Finals`, `DavisCup`, `Olympics`, `Challenger` (majuscules comprises) |
| `GET /tournaments/2025-520` | Une édition d'un tournoi |
| `GET /matches?playerId=103819` | Matchs, du tournoi le plus récent au plus ancien |
| `GET /matches?playerId=103819&season=2017&surface=Grass` | Filtres combinés ; surfaces : `Hard`, `Clay`, `Grass`, `Carpet` |
| `GET /matches?tournamentId=2025-520` | Matchs d'une édition d'un tournoi |
| `GET /matches?playerId=103819&opponentId=104745` | Tous les matchs entre deux joueurs, forfaits compris |
| `GET /matches/{id}` | Un match |

Le face-à-face et les statistiques ne comptent ni les forfaits avant match ni les matchs interrompus. Par défaut, ils se limitent aux tableaux principaux du circuit principal, comme les bilans habituels ; `includeChallengers=true` ajoute les challengers et les qualifications (il existe aussi pour le face-à-face). Les listes de joueurs, de tournois et de matchs montrent toujours tout.

Le classement Elo n'est pas en direct : `latestTournamentDate` donne la date de début du dernier tournoi pris en compte. Un joueur est actif s'il a joué dans les 52 semaines qui précèdent cette date, toutes surfaces confondues.

Sur une surface, `rating` est la moyenne de la note globale et de la note calculée avec les seuls matchs de cette surface, comme sur Tennis Abstract. Les deux notes et le nombre de matchs sur la surface sont dans `surfaceDetails`. Un joueur sans match sur la surface n'y figure pas.

Dans `/players/{id}/elo`, `peak` donne la meilleure note en carrière et la date de début du tournoi où elle a été atteinte. Il vaut `null` si le joueur a 20 matchs comptés ou moins. Les notes par surface y sont celles calculées avec les seuls matchs de la surface, sans moyenne avec la note globale.

`/players/{id}/elo/history` renvoie toute la carrière en une fois, sans pagination, pour tracer une courbe : 575 tournois au maximum. Le sommet donné par `/players/{id}/elo` peut dépasser un peu tous les points, car il est relevé après chaque match, et l'historique à la fin de chaque tournoi.

La probabilité de victoire utilise les dernières notes de chaque joueur. Pour un joueur retraité ou absent (`isActive` à `false`), elle suppose qu'il a gardé le niveau de ses derniers matchs : elle est donc moins fiable. Si l'un des deux n'a aucun match sur la surface, seules les notes globales comptent (`usesSurfaceRatings` à `false`).

Les autres listes acceptent `page` (1 par défaut) et `pageSize` (20 par défaut, 100 au maximum). Les erreurs suivent le format `ProblemDetails`. La description OpenAPI est sur `/openapi/v1.json`.

## Architecture

### Trajet des données

```mermaid
flowchart LR
    csv["Fichiers CSV<br/>(Jeff Sackmann)"] --> importer["Importer<br/>import, puis calcul Elo"]
    importer --> db[("PostgreSQL")]
    migrations["Migrations<br/>création des tables"] --> db
    db --> api["API<br/>lecture seule"]
    api -->|JSON| client["Client HTTP"]
```

L'import et l'API sont deux programmes séparés. L'import se lance à la main et écrit dans la base ; l'API ne fait que la lire. Les notes Elo sont donc calculées une fois par import, pas à chaque requête.

### Projets

```mermaid
flowchart TD
    api["Api<br/>endpoints, services, DTO"] --> infra["Infrastructure<br/>EF Core, import des CSV"]
    importer["Importer<br/>programme console"] --> infra
    api --> core["Core<br/>domaine, calcul Elo"]
    infra --> core
```

Une flèche signifie « dépend de ». `Core` ne dépend de rien : les règles métier, comme le calcul Elo, se testent sans base de données.

| Projet | Rôle |
| --- | --- |
| `src/TennisElo.Api` | Endpoints HTTP et configuration |
| `src/TennisElo.Core` | Domaine et logique métier, sans dépendance |
| `src/TennisElo.Infrastructure` | Accès à PostgreSQL, import des CSV et enregistrement des notes Elo |
| `src/TennisElo.Importer` | Programme console qui lance l'import, puis le calcul de l'Elo |
| `tests/TennisElo.Core.Tests` | Tests unitaires |
| `tests/TennisElo.Api.IntegrationTests` | Tests d'intégration, avec une base PostgreSQL temporaire (Docker requis) |

## Choix techniques

- **PostgreSQL plutôt que SQLite.** Il est courant en entreprise et simple à lancer avec Docker. SQLite aurait suffi pour ce volume, mais il est plus éloigné d'un environnement de production.
- **Entity Framework Core plutôt que du SQL écrit à la main.** Les requêtes sont typées et le schéma évolue par migrations versionnées. En contrepartie, il faut surveiller le SQL généré.
- **Pas de repository.** Le `DbContext` joue déjà ce rôle, et une couche de plus répéterait ses méthodes. En contrepartie, l'API dépend directement d'EF Core.
- **Minimal APIs plutôt que contrôleurs.** Elles demandent moins de code pour une petite API. Les endpoints valident la requête, appellent un service et renvoient un DTO.
- **Import idempotent.** Chaque ligne est ajoutée ou mise à jour selon la clé de la source, et un index unique refuse les doublons. Un code inconnu arrête l'import au lieu d'être ignoré, car il fausserait les statistiques en silence.
- **Recalcul complet de l'Elo à chaque import.** Une note dépend de tous les matchs précédents, donc corriger un ancien match change les suivantes. Tout recalculer prend quelques secondes et évite de gérer des mises à jour partielles.
- **Tests d'intégration sur un vrai PostgreSQL, avec Testcontainers.** La base en mémoire d'EF Core ne vérifie ni les index uniques ni les clés étrangères. En contrepartie, il faut Docker pour lancer les tests.
- **Migrations dans un service séparé.** Avec Docker Compose, elles s'appliquent avant le démarrage de l'API. Si l'API s'en chargeait, chaque instance essaierait de modifier le schéma.
- **Serilog pour les logs.** Chaque requête donne une ligne avec son adresse, son statut et sa durée. Hors développement, les logs sont en JSON, pour être filtrés par champ plutôt que cherchés dans du texte.
- **Swagger UI, avec l'OpenAPI intégré à .NET.** .NET génère la description des endpoints, mais ne fournit pas de page pour les essayer. Seule cette page vient d'un paquet externe.

## Les notes Elo

À la fin de chaque import, toutes les notes Elo sont recalculées à partir des matchs, puis remplacées en une seule transaction dans trois tables, `PlayerRatings`, `PlayerSurfaceRatings` et `PlayerRatingHistory`. Ces tables ne se modifient jamais à la main.

`PlayerRatings` contient la note globale, avec une ligne par joueur ayant au moins un match compté :

| Colonne | Contenu |
| --- | --- |
| `PlayerId` | Joueur (clé primaire, et clé étrangère vers `Players`) |
| `Rating` | Note après son dernier match compté ; tout joueur commence à 1200 |
| `MatchesPlayed` | Nombre de matchs comptés dans l'Elo |
| `LastTournamentDate` | Début du tournoi de son dernier match compté |
| `PeakRating` | Meilleure note en carrière ; vide jusqu'à 20 matchs comptés |
| `PeakTournamentDate` | Début du tournoi où cette meilleure note a été atteinte pour la première fois |

`PlayerSurfaceRatings` contient la note calculée avec les seuls matchs d'une surface, avec une ligne par joueur et par surface jouée. Elle a les mêmes colonnes, limitées à cette surface, plus :

| Colonne | Contenu |
| --- | --- |
| `Surface` | `Hard`, `Clay` ou `Grass` (forme la clé primaire avec `PlayerId`) |

`PlayerRatingHistory` contient les notes à la fin de chaque tournoi, avec une ligne par joueur et par tournoi ayant au moins un match compté (448 397 lignes). Un tournoi n'a qu'une surface, donc les deux notes tiennent sur la même ligne :

| Colonne | Contenu |
| --- | --- |
| `PlayerId`, `TournamentId` | Joueur et tournoi (clé primaire à eux deux, et clés étrangères) |
| `Rating`, `MatchesPlayed` | Note globale et nombre de matchs comptés depuis le début de la carrière |
| `SurfaceRating`, `SurfaceMatchesPlayed` | Les mêmes sur la surface du tournoi ; vides sur moquette ou si la surface est inconnue |

L'historique est par tournoi et non par match, car la source ne donne que la date de début du tournoi.

La moquette n'a pas de note propre, car le circuit ne l'utilise plus (dernier match des données en février 2017). Ses matchs et ceux dont la surface est inconnue comptent seulement dans la note globale.

Les forfaits, les matchs interrompus et les abandons trop précoces ne comptent pas.

### Le sommet de carrière

- **Les 20 premiers matchs ne comptent pas.** Au début, une seule victoire peut rapporter plus de 100 points : la note est encore une estimation grossière. Sans cette règle, 931 des 3 820 joueurs ayant plus de 20 matchs auraient leur sommet dans cette période.
- **Sur une surface, le sommet est celui de la note calculée sur cette surface**, pas de la moyenne avec la note globale. Le sommet de cette moyenne peut tomber sur une autre surface : pour Rafael Nadal sur terre battue, ce serait pendant un tournoi sur dur.

### Pourquoi compter les challengers et les qualifications ?

Un joueur arrive sur le circuit principal après des dizaines de matchs en dessous. Sans eux, l'Elo le découvre comme un inconnu. Une simulation sur l'historique le confirme : chaque match est prédit avec les notes d'avant le match, puis le pronostic est comparé au résultat. La mesure porte sur les mêmes 37 337 matchs du circuit principal, de 2013 à 2026.

| Matchs utilisés | Note de départ | Score de Brier | Bons pronostics |
| --- | --- | --- | --- |
| Circuit principal seul | 1500 | 0,2155 | 65,9 % |
| Tous | 1500, ou 1200 en challengers et qualifications | 0,2097 | 66,5 % |
| **Tous** | **la même pour tous** | **0,2073** | **66,9 %** |

Le score de Brier est la moyenne des écarts au carré entre la probabilité annoncée et le résultat : plus il est bas, mieux c'est.

### Pourquoi 1200 au départ, pour tous ?

- **La même note pour tous :** on pourrait croire qu'un débutant en challenger doit partir plus bas. D'après la mesure ci-dessus, cela dégrade les prédictions.
- **1200 plutôt que 1500 :** seul l'écart entre deux notes compte, donc les prédictions sont identiques. Avec 1500, toutes les notes seraient 300 points plus hautes. 1200 garde une échelle proche de celle de Tennis Abstract, qui part aussi d'un peu plus de 1200 depuis qu'il inclut les challengers.

### Les notes sont-elles crédibles ?

Elles ont été comparées au [classement Elo de Tennis Abstract](https://tennisabstract.com/reports/atp_elo_ratings.html) du 14 décembre 2026 (100 premiers joueurs). Les données du projet s'arrêtent début juin 2026 : comparer les notes actuelles mélangerait la méthode et six mois de matchs. La comparaison porte donc sur la **meilleure note en carrière**, que Tennis Abstract publie avec son mois, pour les 74 joueurs qui l'ont atteinte avant juin 2026.

- **Corrélation de 0,993** entre les deux séries.
- **Même période :** pour 68 joueurs sur 74, le sommet tombe au même moment, à deux mois près.
- **Écart moyen de +27 points**, assez régulier (écart-type de 16 points). Il tient à l'échelle et ne change pas les comparaisons entre joueurs.

| Joueur | Tennis Abstract | TennisElo |
| --- | --- | --- |
| Novak Djokovic | 2437 (mai 2016) | 2446 (février 2016) |
| Jannik Sinner | 2335 (mai 2026) | 2418 (mai 2026) |
| Carlos Alcaraz | 2305 (mars 2026) | 2352 (mars 2026) |
| Daniil Medvedev | 2196 (janvier 2022) | 2218 (janvier 2022) |
| Alexander Zverev | 2175 (janvier 2022) | 2200 (janvier 2022) |
| Stefanos Tsitsipas | 2138 (mai 2021) | 2164 (mai 2021) |

L'écart est plus grand pour quelques joueurs, comme Sinner. La pénalité après une longue absence, que ce projet n'applique pas, est une explication possible, non vérifiée. Autre limite : la liste ne contient que des joueurs classés fin 2026, donc aucun ancien champion retraité. Les 20 premiers matchs de chaque joueur sont exclus de la recherche du sommet, car la note y varie trop.

### Les probabilités sont-elles justes ?

Chaque match du circuit principal est prédit avec les notes d'avant ce match, puis comparé au résultat. Les réglages ont été choisis sur 2013-2019 (20 065 matchs) et contrôlés sur 2020-2026 (17 357 matchs). Pour refaire la mesure sur la base, sans rien y écrire :

```
dotnet run --project src/TennisElo.Importer -- calibrate
```

**Poids de la surface.** La moyenne à parts égales, reprise de Tennis Abstract, convient aussi à ces données : aucun autre poids n'est nettement meilleur.

| Poids de la note de surface | Brier, réglage | Brier, contrôle |
| --- | --- | --- |
| 0 % (note globale seule) | 0,2017 | 0,2110 |
| 30 % | 0,1995 | 0,2092 |
| **50 %** | **0,1992** | **0,2094** |
| 70 % | 0,1999 | 0,2108 |
| 100 % (note de surface seule) | 0,2026 | 0,2145 |

**Longueur du match.** En 3 sets, les probabilités brutes étaient trop sûres d'elles, car un match court laisse plus de place aux surprises. L'écart de notes y est donc multiplié par 0,8. Voici la part de victoires du favori, en 3 sets, sur la période de contrôle :

| Annoncé | Réel | Annoncé après correction | Réel |
| --- | --- | --- | --- |
| 55,0 % | 53,9 % | 54,9 % | 54,9 % |
| 64,8 % | 60,4 % | 64,7 % | 62,9 % |
| 74,9 % | 70,7 % | 74,4 % | 74,2 % |
| 84,4 % | 79,6 % | 84,2 % | 85,8 % |
| 93,8 % | 90,4 % | 93,1 % | 94,2 % |

En 5 sets, aucune correction n'est appliquée : celle qui a été testée n'améliorait pas la période de contrôle. Les favoris annoncés vers 85 % y gagnent un peu plus souvent que prévu (89,7 % sur 535 matchs).

Limite : la note de départ à 1200 a été choisie sur 2013-2026. La période de contrôle n'est donc pas entièrement neuve pour ce réglage.

## Sources

- **Données :** historiques de matchs compilés par [Jeff Sackmann / Tennis Abstract](https://github.com/JeffSackmann), sous licence [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/) (attribution, usage non commercial, partage dans les mêmes conditions). Elles ne sont pas redistribuées ici. Ses dépôts d'origine `tennis_atp` et `tennis_wta` n'étant plus accessibles (constaté en décembre 2026), les fichiers viennent d'un miroir tiers, [tennis-sackmann-archive](https://github.com/Aneeshers/tennis-sackmann-archive), au commit `8373358`. Les données ATP s'arrêtent à Roland-Garros 2026 pour le circuit principal, et au 1er juin 2026 pour les challengers (date de début du tournoi).
- **Méthode Elo :** inspirée de celle documentée par [Tennis Abstract](https://www.tennisabstract.com/). Ce projet en est une réimplémentation, d'après l'article [An Introduction to Tennis Elo](https://www.tennisabstract.com/blog/2019/12/03/an-introduction-to-tennis-elo/). L'article ne donne pas les constantes du facteur K : la formule utilisée, `250 / (matchs joués + 5)^0,4`, est attribuée à FiveThirtyEight par des [sources secondaires](https://hongsuh7.github.io/2020/07/07/tennis-1.html). Différences assumées : pas de pénalité après une longue absence, et une note de départ identique à tous les niveaux.

## Licence

Code sous licence [MIT](LICENSE). Elle ne couvre pas les données, qui restent sous CC BY-NC-SA 4.0.
