# PLAN — TennisElo

Feuille de route et suivi. À mettre à jour à la fin de chaque session de travail : cocher ce qui est fait, noter ce qui bloque, ajouter les décisions prises.

## État actuel

- Date de dernière mise à jour : 2026-12-16
- Phase : semaine 0 — mise en place du dépôt
- Prochaine tâche : proposer le modèle de données (semaine 1)

## Feuille de route

### Semaine 0 — Mise en place
- [x] Dépôt GitHub créé, cloné, `.gitignore` .NET, licence MIT, README minimal
- [x] Solution et projets (`Api`, `Core`, `Infrastructure`, deux projets de tests)
- [x] `docker-compose.yml` avec PostgreSQL ; l'API démarre
- [x] Workflow GitHub Actions : build + tests au vert
- [ ] Un premier test unitaire dans `Core.Tests`
- [x] `CLAUDE.md` et `docs/PLAN.md` en place

### Semaine 1 — Données
- [x] Source et licence des données vérifiées, téléchargement documenté dans le README
- [ ] Modèle de données (joueurs, tournois, matchs) et migration initiale
- [ ] Import des CSV ATP, idempotent
- [ ] Premiers endpoints de lecture (joueurs, matchs)

### Semaine 2 — API
- [ ] Filtres, pagination, validation, gestion d'erreurs (`ProblemDetails`)
- [ ] Face-à-face entre deux joueurs
- [ ] Statistiques par surface et par année

### Semaine 3 — Classement Elo
- [ ] Calcul d'Elo global, avec tests unitaires solides
- [ ] Variante par surface
- [ ] Comparaison de mes valeurs avec les classements publiés par Tennis Abstract (validation, à documenter dans le README)

### Semaine 4 — Qualité
- [ ] Tests d'intégration avec Testcontainers
- [ ] Docker Compose complet (API + base)
- [ ] README avec schéma d'architecture, choix techniques et sources

### Semaines 5-6 — Finitions
- [ ] Déploiement en ligne sur un hébergement gratuit
- [ ] Endpoint de probabilité de victoire + test de calibration sur l'historique
- [ ] Front minimal (page Blazor) ou Swagger seulement
- [ ] Authentification simple (JWT), optionnelle

## Décisions prises

- 2026-12-15 : projet en C# / .NET (backend), car le C# est le point fort et c'est là que les offres juniors récentes sont les plus nombreuses.
- 2026-12-15 : PostgreSQL plutôt que SQLite (courant en entreprise, gratuit, Docker simple).
- 2026-12-15 : données Sackmann non versionnées (licence propre).
- 2026-12-15 : le classement Elo n'est pas le produit ; le produit est l'API propre, testée et déployée.
- 2026-12-16 : données prises dans le miroir `Aneeshers/tennis-sackmann-archive` (commit `8373358`), car les dépôts d'origine `tennis_atp` et `tennis_wta` renvoient une erreur 404. Les données ATP s'arrêtent au tournoi commençant le 2026-05-25 : l'API devra indiquer cette date avec le classement Elo.
- 2026-12-16 : licence des données confirmée, CC BY-NC-SA 4.0 : citer Jeff Sackmann, rester non commercial, partager les données dérivées sous la même licence.

## Constats sur les données ATP

Analyse du 2026-12-16 sur les 59 fichiers `atp_matches_YYYY.csv` (199 389 matchs, 1968-2026) :

- `(tourney_id, match_num)` est unique : clé naturelle possible pour un import idempotent.
- `tourney_date` est la date du tournoi, pas celle du match. `match_num` contredit l'ordre des tours dans 82 tournois sur 8 672 : ne pas s'y fier seul pour ordonner les matchs.
- 1 307 forfaits avant match (`W/O`) et environ 4 200 abandons ou disqualifications.
- 90 matchs avec le joueur fictif « Unknown » (`199999`).
- 2 990 matchs sans surface, dont 53 depuis 1991.
- Statistiques de service absentes de presque la moitié des matchs, surtout avant 1991.
- Homonymes et noms variables : identifier les joueurs par ID, jamais par nom.

## Questions ouvertes

- Périmètre de l'import : seulement `atp_players.csv` et `atp_matches_YYYY.csv` au départ ? (proposé)
- Elo : exclure les `W/O` (proposé) ; quelle règle pour les abandons ?
- Hébergement gratuit à choisir pour le déploiement.
- Faut-il couvrir la WTA dès le départ ou seulement l'ATP ? (par défaut : ATP d'abord)
