# NuGet publishing guide

Operational procedure to publish `LyraEuropa.Blazor` on NuGet.org. The versioning policy is in [versioning.md](versioning.md); this guide describes only the actions and the links.

Repository: `LyraEuropa/LyraEuropa.Blazor`. Version declared in `src/LyraEuropa.Blazor/LyraEuropa.Blazor.csproj`: `1.2.0`.

## Principle

Publishing is never manual. The `.github/workflows/publish-nuget.yml` workflow is triggered on the `release: published` event, finds the green CI run of the targeted commit, downloads the already validated `nuget-package` artifact, verifies its provenance, version, contents and symbols, then pushes that exact package. It rebuilds nothing. No API key is stored: authentication goes through NuGet trusted publishing (OIDC).

Consequence: a package can be published only if it comes from a successful CI run on the commit of the release.

## Prerequisites, to check once

| Setting | Where | Expected |
| --- | --- | --- |
| `release` environment | https://github.com/LyraEuropa/LyraEuropa.Blazor/settings/environments | Exists, with the wanted protections |
| `NUGET_USER` secret | https://github.com/LyraEuropa/LyraEuropa.Blazor/settings/secrets/actions | NuGet.org account name, not an API key |
| Trusted publishing | https://www.nuget.org/account/trustedpublishing | Declares the repository, the `publish-nuget.yml` workflow and the `release` environment |

## Steps

0. **Replay CI locally, in Release, on the commit to publish.** A `main` that is red in CI is public and forces redoing the release. Replay in the order of `.github/workflows/ci.yml`: tests with coverage (`dotnet test` of CI, `--coverlet`), `eng/Test-Coverage.ps1`, `eng/Test-Crap.ps1`, then `eng/Test-PublicApi.ps1` after rebuilding `eng/LyraEuropa.PublicApiGuard` in Release (otherwise the guard reads a stale copy of the library and passes wrongly), `eng/Test-Budgets.ps1`, `dotnet pack` and the package checks (`Test-Package.ps1`, `Test-PackageFixtures.ps1`, `Test-Budgets.ps1 -PackagePath`).

   The version that the showcase displays opens `site/LyraEuropa.Blazor.Showcase/wwwroot/release-notes.json`: when the version changes, add the entry of the new version at its top, taken from `CHANGELOG.md` and written for readers (`ShowcaseReleaseNotesTests` fails otherwise).

1. **Export to the public repository.** Development happens in another repository. A version reaches the public `main` as one commit on top of the previous version, without the development history and without the internal documents (audits, reviews, runbooks, retrospectives). The push of the public `main` is the decision of the owner.

   Below, `<export>` is a new empty folder and `<development>` the path or the address of the development repository, whose `develop` holds the commit replayed at step 0.

   ```bash
   git clone https://github.com/LyraEuropa/LyraEuropa.Blazor.git <export>
   git -C <export> fetch <development> develop
   git -C <export> read-tree FETCH_HEAD
   git -C <export> checkout-index -a -f
   git -C <export> rm -r -q --cached docs/audits docs/reviews docs/runbooks docs/retrospectives
   git -C <export> commit -m "LyraEuropa.Blazor 1.2.0"
   git -C <export> diff --name-status FETCH_HEAD HEAD
   ```

   The last command lists deletions only (`D`), all in these four folders. Check that the author and the committer are the public identity (`git -C <export> log -1 --format=fuller`), and run the public content check on `<export>`: the only former name it may find is `OmniEurope.Blazor`, in the migration notes. Then push:

   ```bash
   git -C <export> push origin main
   ```

   Never push the `main` or the tags of the development repository there: they belong to the former package.

2. **Wait for green CI on this commit.** This run produces the published artifact.

   https://github.com/LyraEuropa/LyraEuropa.Blazor/actions/workflows/ci.yml?query=branch%3Amain

3. **Create the Release.** It triggers the publication.

   https://github.com/LyraEuropa/LyraEuropa.Blazor/releases/new

   Tag: the exact version of the `.csproj`, without a prefix (`1.2.0`). Target: `main` of the public repository, at the exported commit. The workflow refuses to publish if this tag is not a version number, if it does not point to the published commit, or if this commit is not on `main`; it then compares the tag with the package version and fails on a mismatch. Each published version thus keeps its tag on `main`.

4. **Follow the publication.**

   https://github.com/LyraEuropa/LyraEuropa.Blazor/actions/workflows/publish-nuget.yml

5. **Check the package.** Indexing takes a few minutes.

   https://www.nuget.org/packages/LyraEuropa.Blazor

The symbols (`.snupkg`) go in the same `dotnet nuget push` call; NuGet.org routes them to its symbol server.

## Dependencies

`.github/dependabot.yml` checks each week the .NET SDK floor (`global.json`) and the NuGet packages (`Directory.Packages.props`) and opens one merge request per newer version, without ever making a build fail; NuGet minor updates and patches are grouped. Only the three `Microsoft.CodeAnalysis` packages are excluded from it: they follow the compiler of the SDK floor. The frozen packages and their reasons are in `eng/dependency-policy.json`, and `eng/Test-DependencyPolicy.ps1` makes it a CI guard. Those marked `toolchain-bound` are not raised: their version follows that of the toolchain.
