# Convention analyzers

The `eng/LyraEuropa.Analyzers` project provides the `GEN*` diagnostics compiled with the RCL; `src/LyraEuropa.Blazor.Analyzers` provides `OE0001`, shipped in the package (see below). `.editorconfig` carries the severity of the `GEN*` (`OE0001` is an error by its descriptor) and `tests/LyraEuropa.Blazor.Tests/ConventionGuardTests.cs` protects the conventions that need a repository-wide view.

| Diagnostic | Contract | Severity (`.editorconfig`) | Applicability to the RCL |
| --- | --- | --- | --- |
| `GEN001` | no direct injection of a data context | error | active, no context expected |
| `GEN002` | data access through a repository | error | active as prevention |
| `GEN003` | clock injected through `TimeProvider` | error | active |
| `GEN004` | no `@code` block in the shipped Razor files | error (`*.razor`, `*.cshtml`) | active |
| `GEN005` | correct order of query operations | error | active as prevention |
| `GEN006` | potentially unbounded materialization | warning, hence error under `TreatWarningsAsErrors` | active |
| `GEN007` | explicit authorization of controllers | error | active as prevention, no controller expected |
| `GEN008` | partial types limited to the allowed reasons | error | active; Razor code-behind files are recognized |

The descriptors declare a lower default severity (`GEN001` error, `GEN006` information, the others warning); `.editorconfig` raises them as above for this repository, and the `Migrations` folders turn off `GEN003` and `GEN008`.

SDK 11 Blazor analyzer rule turned off: `BL0016` (guard each JavaScript interop call with a `try/catch`) is at `none` in `.editorconfig`, by decision of the user on 2026-11-11 valid for all projects, because it contradicts the rule "no `try/catch` unless required"; a JavaScript failure reaches the `ErrorBoundary` and the logs.

The dedicated `eng/LyraEuropa.Analyzers.Tests` suite runs each diagnostic against a positive case and a negative case through a real Roslyn compilation. The semantic rules bind the BCL, LINQ, EF and ASP.NET Core symbols instead of relying on their text or on a homonymous name. `GEN008` accepts as proof of generation only the attributes of known generators; a user `partial` method without a body does not constitute an exemption.

The non-applicable rules remain preventive safeguards; they justify no application layer, repository or fictitious controller.

## Analyzer shipped in the package: `OE0001`

The `GEN*` rules serve only the build of this repository. `src/LyraEuropa.Blazor.Analyzers`, by contrast, is shipped to consumers: the NuGet package carries `analyzers/dotnet/cs/LyraEuropa.Blazor.Analyzers.dll`, the only entry allowed under `analyzers/` by `eng/Test-Package.ps1` (the compiler that loads the analyzer provides Roslyn, the package embeds no copy of it). It references `Microsoft.CodeAnalysis.CSharp` `5.0.0` (`VersionOverride`), the Roslyn of SDK 10.0.100: the package accepts net10.0 consumers on any .NET 10 SDK, and a compiler refuses an analyzer that references a Roslyn newer than its own (CS9057). The repository's `GEN*` analyzers follow the central version (5.9.0). `eng/Test-Package.ps1` checks this bound in the package.

| Diagnostic | Severity | Contract |
| --- | --- | --- |
| `OE0001` | error | a LyraEuropa.Blazor component receives no PascalCase attribute that it does not have as a parameter (`LyraBadge has no parameter 'IconName'`); on a component that captures no attribute (`LyraComponentsHost`, `LyraBootSplash`, validators, `LyraUnsavedChangesGuard`), no unknown attribute, even in lowercase; and never `class` or `id` in lowercase, to be written `Class` and `Id` (PLAN-007) |

Components capture the attributes they do not declare; without this rule, a removed or misspelled parameter compiled and became an HTML attribute. The analyzer reads the code that the Razor generator emits (`OpenComponent<T>` ... `CloseComponent` block): a recognized parameter is written there as `AddComponentParameter(n, nameof(T.Name), value)`, an unknown attribute keeps its name as a literal, `AddComponentParameter(n, "Name", value)`. A literal that starts with an ASCII uppercase letter, on a component of the `LyraEuropa.Blazor` assembly where neither it nor its base types have a public `[Parameter]` property of that name (ignoring case, like Blazor), is an error reported at its line in the `.razor` file. `class` and `id` are refused in lowercase: use `Class` and `Id`. The other lowercase attributes, including `aria-*` and `data-*`, are allowed only if the component captures additional attributes; components without capture refuse any unknown attribute. `@attributes` (`AddMultipleAttributes`) are not inspected statically and remain subject to the runtime guard. The generator leaves this literal in a `#line hidden` area: the location is found again in the `.razor` itself, from the last position the generator tied to it.

At render time, `CspAttributeGuard` serves as a safety net: a captured PascalCase attribute throws `InvalidOperationException` (`LyraBadge has no parameter 'IconName'.`), including when it exists only at runtime; it likewise refuses `class` and `id` in any case.

Consumption:

- through the NuGet package, nothing to do: the analyzer comes with the library;
- through a `ProjectReference` to the RCL, the packaged analyzer does not arrive. The consuming project adds one line next to its reference:

  ```xml
  <ProjectReference Include="chemin/vers/src/LyraEuropa.Blazor.Analyzers/LyraEuropa.Blazor.Analyzers.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
  ```

In this repository, `Directory.Build.props` puts this line on the RCL, the showcase, the samples and the tests. The `tests/LyraEuropa.Blazor.Analyzers.Tests` suite runs the rule on the real output of the Razor generator (`Fixtures/*.razor.g.cs.txt` files, paths neutralized), including the generic components with inferred type that the generator writes in `TypeInference` methods.
