using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>A processing log with a line of each level, the error line carrying its exception; search and line wrapping are parameters.</summary>
public partial class LogViewerExample
{
    /// <summary>Whether the search field is shown above the lines.</summary>
    [Parameter]
    public bool ShowSearch { get; set; } = true;

    /// <summary>Whether a long line folds instead of scrolling sideways.</summary>
    [Parameter]
    public bool Wrap { get; set; }

    private IReadOnlyList<LyraLogLine> Lines { get; } =
    [
        new("Looking up the case", LyraLogLevel.Trace),
        new("Connection established", LyraLogLevel.Debug),
        new("Processing started", LyraLogLevel.Information),
        new("Missing document", LyraLogLevel.Warning),
        // A line as long as real ones get, with the exception that caused it: the log scrolls sideways
        // rather than wrapping it (unless Wrap is on).
        new("Validation rejected : System.IO.IOException: The process cannot access the file 'D:\\exports\\2026-10-23\\quarterly-report-final.xlsx' because it is being used by another process.", LyraLogLevel.Error),
        new("Processing aborted", LyraLogLevel.Critical)
    ];
}
