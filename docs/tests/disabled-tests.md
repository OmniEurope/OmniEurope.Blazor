# Disabled tests

Register of disabled tests ("Running tests and failing tests" rule): each test carries a `Skip` that points here. Re-enabling a test removes its line.

| Test | Error | Date | Suspected cause |
| --- | --- | --- | --- |
| `AppBarComponentTests.TextBoxDebounce_RaisesOnlyTheLastValue_AfterThePause` | `Assert.Empty() Failure: Collection was not empty, Collection: ["a"]` (net10.0, full suite, 3.1 s); green on targeted rerun | 2026-12-09 | The debounce of `LyraTextBox` waits on the system clock (`Task.Delay(Debounce)`): under a loaded suite, more than 150 ms pass between two inputs and the first one is raised. Expected fix: route the debounce through `TimeProvider` (like `LyraCopyButton`) and drive time in the test. |
