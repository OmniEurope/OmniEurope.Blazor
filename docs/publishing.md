# Guide de publication NuGet

Procédure opérationnelle pour publier `LyraEuropa.Blazor` sur NuGet.org. La politique de versionnement est dans [versioning.md](versioning.md); ce guide ne décrit que les gestes et les liens.

Dépôt : `LyraEuropa/LyraEuropa.Blazor`. Version déclarée dans `src/LyraEuropa.Blazor/LyraEuropa.Blazor.csproj` : `1.0.0`.

## Principe

La publication n'est jamais manuelle. Le workflow `.github/workflows/publish-nuget.yml` se déclenche sur l'événement `release: published`, retrouve le run CI vert du commit ciblé, télécharge l'artefact `nuget-package` déjà validé, vérifie sa provenance, sa version, son contenu et ses symboles, puis pousse ce paquet exact. Il ne reconstruit rien. Aucune clé API n'est stockée : l'authentification passe par le trusted publishing NuGet (OIDC).

Conséquence : un paquet ne peut être publié que s'il provient d'un run CI réussi sur le commit de la release.

## Prérequis, à vérifier une fois

| Réglage | Où | Attendu |
| --- | --- | --- |
| Environnement `release` | https://github.com/LyraEuropa/LyraEuropa.Blazor/settings/environments | Existe, avec les protections voulues |
| Secret `NUGET_USER` | https://github.com/LyraEuropa/LyraEuropa.Blazor/settings/secrets/actions | Nom de compte NuGet.org, pas une clé API |
| Trusted publishing | https://www.nuget.org/account/trustedpublishing | Déclare le dépôt, le workflow `publish-nuget.yml` et l'environnement `release` |

## Étapes

0. **Rejouer la CI en local, en Release, sur le commit à publier.** Un `main` rouge en CI est public et oblige à refaire la release. Rejouer dans l'ordre de `.github/workflows/ci.yml` : tests avec couverture (`dotnet test` de la CI, `--coverlet`), `eng/Test-Coverage.ps1`, `eng/Test-Crap.ps1`, puis `eng/Test-PublicApi.ps1` après avoir reconstruit `eng/LyraEuropa.PublicApiGuard` en Release (sinon la garde lit une copie périmée de la bibliothèque et passe à tort), `eng/Test-Budgets.ps1`, `dotnet pack` et les contrôles du paquet (`Test-Package.ps1`, `Test-PackageFixtures.ps1`, `Test-Budgets.ps1 -PackagePath`).

   La version affichée par la vitrine ouvre `site/LyraEuropa.Blazor.Showcase/wwwroot/release-notes.json` : quand la version change, y ajouter en tête l'entrée de la nouvelle version, tirée du `CHANGELOG.md` et écrite pour les lecteurs (`ShowcaseReleaseNotesTests` échoue sinon).

1. **Publier `main`.** Le push de `main` n'a lieu qu'à la demande explicite du propriétaire, dans le message courant.

   ```bash
   git push origin main
   ```

2. **Attendre la CI verte sur ce commit.** C'est ce run qui produit l'artefact publié.

   https://github.com/LyraEuropa/LyraEuropa.Blazor/actions/workflows/ci.yml?query=branch%3Amain

3. **Créer la Release.** Elle déclenche la publication.

   https://github.com/LyraEuropa/LyraEuropa.Blazor/releases/new

   Tag : la version exacte du `.csproj`, sans préfixe (`1.0.0`). Cible : `main`. Le workflow refuse de publier si ce tag n'est pas un numéro de version, s'il ne pointe pas sur le commit publié, ou si ce commit n'est pas sur `main` ; il compare ensuite le tag à la version du paquet et échoue en cas d'écart. Chaque version publiée garde ainsi son tag sur `main` (exception : `0.1.0-alpha.1` et `1.0.0`, publiées avant la réécriture de l'historique du 2026-09-07, dont les commits ne sont pas sur `main`).

4. **Suivre la publication.**

   https://github.com/LyraEuropa/LyraEuropa.Blazor/actions/workflows/publish-nuget.yml

5. **Vérifier le paquet.** L'indexation prend quelques minutes.

   https://www.nuget.org/packages/LyraEuropa.Blazor

Les symboles (`.snupkg`) partent dans le même appel `dotnet nuget push`; NuGet.org les route vers son serveur de symboles.

## Dépendances

`.github/dependabot.yml` vérifie chaque semaine le plancher du SDK .NET (`global.json`) et les paquets NuGet (`Directory.Packages.props`) et ouvre une demande de fusion par version plus récente, sans jamais faire échouer un build ; les mises à jour mineures et correctifs NuGet sont groupées. Seuls les trois paquets `Microsoft.CodeAnalysis` en sont exclus : ils suivent le compilateur du plancher du SDK. Les paquets gelés et leurs motifs sont dans `eng/dependency-policy.json`, et `eng/Test-DependencyPolicy.ps1` en fait une garde CI. Ceux marqués `toolchain-bound` ne se montent pas : leur version suit celle de la chaîne d'outils.
