using System.Globalization;
using Microsoft.AspNetCore.Components;
using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>A tree grid with expand and collapse buttons and an Excel export of the whole tree.</summary>
public partial class DataGridTreeExample
{
    private LyraDataGrid<StatementLine>? _grid;

    [Inject]
    private LyraTableExportDownloader Downloader { get; set; } = default!;

    private Task ExpandAsync() => _grid?.ExpandAllTreeRowsAsync() ?? Task.CompletedTask;

    private Task CollapseAsync() => _grid?.CollapseAllTreeRowsAsync() ?? Task.CompletedTask;

    // A table the example builds itself, every line at its depth: the label indented by two spaces a level.
    private Task ExportAsync()
    {
        static IEnumerable<StatementLine> Flatten(IEnumerable<StatementLine> lines) =>
            lines.SelectMany(line => Flatten(line.Children ?? []).Prepend(line));
        static LyraTableExportCell Amount(decimal value) => new(value.ToString("C0", CultureInfo.CurrentCulture)) { Number = value };
        var document = new LyraTableExportDocument
        {
            Title = "Income statement",
            Columns =
            [
                new("Item", LyraTableExportValueKind.Text),
                new("2025", LyraTableExportValueKind.Number),
                new("2026", LyraTableExportValueKind.Number)
            ],
            Rows = Flatten(StatementLine.Sample)
                .Select(line => (IReadOnlyList<LyraTableExportCell>)[new(new string(' ', line.Level * 2) + line.Label), Amount(line.Previous), Amount(line.Current)])
                .ToArray()
        };
        return Downloader.DownloadAsync(document, LyraTableExportFormat.Excel, "Income statement");
    }
}
