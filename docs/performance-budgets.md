# Performance budgets

The budgets are regression ceilings, not targets to reach.

The CSS sheet has no size budget, removed at the request of the owner on 2026-09-18. `eng/Test-Budgets.ps1` only checks that the shipped copy is the minified copy produced by the Release build (`eng/LyraEuropa.Stylesheet.targets`): with `-PackagePath`, it reads it in the package itself and fails if it still contains a comment.

The assembly budget went from 1.5 to 2 MiB on 2026-09-18, by decision of the owner: the DLL reached 1,557,504 bytes (99 %) after the arrival of the components of a client application, of the theme and palette catalogue and of the date and time pickers, and the app bar components remained to be added.
It went from 2 to 3 MiB on 2026-10-09, by decision of the owner: the DLL reached 2,113,024 bytes (101 %) with the range navigator of the charts, the Trou blanc theme and the content width.
The NuGet package budget went from 2 to 3 MiB on 2026-10-23, by decision of the owner, at the ceiling of the assembly: 1.9.0 reached 2.01 MiB through real growth (assembly, XML documentation, script modules), with no stray content.
Since 2026-11-11, by decision of the owner, the package targets net10.0 and net11.0 and therefore carries one assembly per framework: its budget becomes 3 MiB per shipped framework (6 MiB today), counted in the package itself, and each assembly keeps its own budget of 3 MiB.
Both budgets went from 3 to 4 MiB (per shipped framework for the package) on 2026-12-22, by decision of the owner: the ready-made pages, the first being the system journal, ship in this package rather than in a second one.

| Artifact or scenario | Release budget |
|---|---:|
| Main assembly (each framework) | 4 MiB |
| `.nupkg` NuGet package | 4 MiB per shipped framework |
| Rendering of 1,000 bUnit buttons | 5 s and 160 MiB allocated |
| Local DataGrid, source of 10,000 rows, page of 50 | 3 s and 160 MiB allocated |
| SVG of 1,000 points | 3 s and 80 MiB allocated |
| `LyraChart` chart of 1,000 points with their hover areas | 3 s and 40 MiB allocated |
| `LyraSpreadsheet` of 1,000 rows x 10 columns (10,000 cells, one formula per row), drawn in full | 3 s and 100 MiB allocated |

`LyraSpreadsheet` draws all its cells, with no window and no virtualization, with two event handlers per cell: its announced practical size is that of the budget, 10,000 cells. The model admits 250,000 (`LyraSpreadsheetData.MaxCells`), but only the bUnit rendering of 10,000 cells is measured, not the cost in the browser; a larger sheet is judged on the real host, and a large volume of read-only rows goes into a virtualized `LyraDataGrid`.

The local DataGrid renders only the requested page, but materializes the filtered and sorted projection before pagination. In `ScrollMode="Virtual"` mode, only the visible window is rendered and the vertical offsets are held in a Fenwick tree, hence at a logarithmic cost per measurement; memory remains proportional to the total number of rows, at the rate of two arrays of heights. Virtualized remote loading bounds its cache to twenty-four blocks. `LyraDataList` with `Virtualize` likewise renders only the items close to the visible area, with the same offset index, while DropDown and the other selectors still materialize all their filtered options. Remote loads cancel the previous request and ignore its stale results.

Three JavaScript modules are split into statically imported submodules, served as distinct files: their first use on a page costs several requests instead of one, in two waves (the entry file, then its parts in parallel), for an unchanged number of bytes. `lyra-grid.js` loads 17 of them (11 parts under `grid/`, `lyra-tooltip.js` and five helpers of `shared/`: placement, outside press, scroll, grid rows and call to .NET), `lyra-focus.js` 17 (11 parts under `focus/` and six helpers of `shared/`: the same five and the reading direction) and `lyra-html-editor.js` 14 (9 parts under `html-editor/`, `lyra-tooltip.js` and four helpers of `shared/`: placement, call to .NET, unsaved input and pending input). `lyra-code-editor.js` and `lyraInterop.js` load three helpers of `shared/` each (call to .NET, unsaved input, pending input). `LyraDataList` imports the grid's entry, `LyraLogViewer` too through `lyra-log-viewer.js` (one more request and one more wave): they therefore also load the column, resize and filter parts they do not use. No budget measures this count; the browser then keeps the modules in cache. Decision of the owner of 2026-10-11: no bundling at build time for now, the question reopens if a measured performance budget is exceeded.

The automated tests use ceilings wide enough to detect an order-of-magnitude explosion. Each scenario runs a warm-up, then retains the median of five measurements. The xUnit collection is serialized and the allocations come from the global counter of the process, not from the current thread alone. This gate deliberately remains a coarse regression detector; any optimization decision requires a dedicated benchmark on a controlled machine, with the SDK version, hardware profile and raw results archived. It does not constitute proof of real virtualization.
