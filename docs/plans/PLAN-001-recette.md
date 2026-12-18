# PLAN-001 - Recette

Fichier réservé de la recette : tout ce qui a été demandé et n'est pas terminé, ligne par ligne, avec son état (`[ ]` à faire, `[~]` en cours, `[x]` fait avec sa preuve, `[!]` bloqué avec la raison).

## Recette

Open items on 2026-12-18 (closed items are in `archive/PLAN-001-recette-fait.md`).

### Demandes du 2026-12-17
- [ ] D17-02 Suite consommateur, a faire apres la prochaine publication d'OE : l'application consommatrice retire de son `app.css` les deux regles locales (`flex-wrap: nowrap` sur l'en-tête et le masque de `.omni-header__brand-name` sous 40rem), puis reverifie l'en-tete a 420 px.
- [x] D18-02 The launcher guard reports 2 outdated NuGet packages (dotnet list package --outdated): update them. Proof: merged 6fd78bf8 (wt/nu18, verified PASS): HtmlSanitizer 11.0.88 -> 11.0.90; dotnet list package --outdated shows only the documented bounds (ASP.NET Core 10.0.16 on net10.0, Roslyn 5.12.0 toolchain-bound, analyzer Roslyn 5.0.0); 0 vulnerable; Release build 0 warning; unit tests 28882, only failure was the public guard on the archive, fixed on develop (ec0e9a5e).
