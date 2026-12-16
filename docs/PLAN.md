# PLAN — TennisElo

Feuille de route et suivi. À mettre à jour à la fin de chaque session de travail : cocher ce qui est fait, noter ce qui bloque, ajouter les décisions prises.

## État actuel

- Date de dernière mise à jour : 2026-12-16
- Phase : semaine 0 — mise en place du dépôt
- Prochaine tâche : vérifier la licence des données, puis proposer le modèle de données (semaine 1)

## Feuille de route

### Semaine 0 — Mise en place
- [x] Dépôt GitHub créé, cloné, `.gitignore` .NET, licence MIT, README minimal
- [x] Solution et projets (`Api`, `Core`, `Infrastructure`, deux projets de tests)
- [x] `docker-compose.yml` avec PostgreSQL ; l'API démarre
- [x] Workflow GitHub Actions : build + tests au vert
- [ ] Un premier test unitaire dans `Core.Tests`
- [x] `CLAUDE.md` et `docs/PLAN.md` en place

### Semaine 1 — Données
- [ ] Modèle de données (joueurs, tournois, matchs) et migration initiale
- [ ] Import des CSV ATP, idempotent ; script ou section du README pour télécharger les données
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
- 2026-12-15 : données Sackmann non versionnées (licence propre, usage non commercial à vérifier avant publication).
- 2026-12-15 : le classement Elo n'est pas le produit ; le produit est l'API propre, testée et déployée.

## Questions ouvertes

- Hébergement gratuit à choisir pour le déploiement.
- Faut-il couvrir la WTA dès le départ ou seulement l'ATP ? (par défaut : ATP d'abord)
