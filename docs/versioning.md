# Versioning, deprecation and breaking changes

The owner chooses the number of every published version. SemVer is a reference point for that choice, not a blocking rule: the number a change would get under SemVer (patch, minor, major) is proposed first, and a different choice is allowed.

- Every breaking change or changed default value is listed in `CHANGELOG.md` ("Breaking changes", "Changed" or "Removed"), with its migration, whatever the number. Read the entry of a version before upgrading to it, a patch included.
- A removed or renamed API may be so without an `[Obsolete]` alias when the owner decides it; otherwise it receives `[Obsolete]` and a documented alternative.
- The complete baseline of the public API (`docs/public-api.txt`, canonical dump of every public or protected type and member of the compiled assembly) and the package content are compared in CI. The limits of the API extraction are documented in [public-api-conventions.md](public-api-conventions.md).

The `<Version>` of `src/LyraEuropa.Blazor/LyraEuropa.Blazor.csproj` is the only source of the number. That project declares it with `TreatAsLocalProperty="Version"`: a build of the solution that passes `-p:Version` (a delivery pipeline that numbers its own releases) numbers the other projects, never the package nor its assembly.

No promise of binary compatibility with another component library is made.

## Numbers before the rename

The numbering restarted at `1.0.0` when the package took its present name (`CHANGELOG.md`). A guide or a comment that cites a version from `1.0.1` to `1.15.5` without naming the package means the package under its former name, and uses the present names of the components. The present package goes through some of those numbers again, from `1.1.0` on: such a version is cited with its package, as in LyraEuropa.Blazor 1.1.0.
