using LyraEuropa.Blazor.Localization;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The export bar of a grid: which formats it offers, the reading of every row the current filters
/// and sorts select (not the page or window on screen), the file handed to the browser, and what the
/// bar says meanwhile and afterwards. Exporting changes nothing of what the grid shows.
/// </summary>
internal sealed class GridExport<TItem>(IGridHost<TItem> grid) : IAsyncDisposable
{
    /// <summary>Rows asked per request of a remote grid.</summary>
    internal const int PageSize = 200;

    private CancellationTokenSource? _cancellation;

    /// <summary>Cancelled when the grid leaves the page: stops a copy still reading its rows.</summary>
    private readonly CancellationTokenSource _lifetime = new();
    private IJSObjectReference? _module;
    private LyraClipboardCopy? _clipboard;

    /// <summary>The format being written, or null.</summary>
    internal LyraTableExportFormat? Running { get; private set; }

    /// <summary>
    /// The grid holds no row and counts none: there is nothing to write. A source that announces no total
    /// (0) while it shows rows still exports.
    /// </summary>
    internal bool NothingToExport => grid.View.IsEmpty && grid.View.TotalCount == 0;

    /// <summary>The last export failed; cleared by the next one.</summary>
    internal bool Failed { get; private set; }

    /// <summary>What the last export left out (a row limit, data that changed), or null when it was complete.</summary>
    internal string? Notice { get; private set; }

    private LyraTableExporter? Exporter => grid.Services.GetService(typeof(LyraTableExporter)) as LyraTableExporter;

    /// <summary>
    /// The buttons are above the rows only when the application says so: by the side it writes for the header
    /// bar, or by keeping them out of the footer (<c>FooterBarExport</c> None), then at the header's end.
    /// </summary>
    private LyraDataGridBarExport HeaderAsked => !grid.ShowHeaderBar
        ? LyraDataGridBarExport.None
        : grid.HeaderBarExport ?? (grid.FooterBarExport == LyraDataGridBarExport.None ? LyraDataGridBarExport.End : LyraDataGridBarExport.None);

    /// <summary>
    /// Without a written side, the buttons are at the bottom right: at the end of the footer bar, which is also
    /// shown for them when only the header bar is asked for. Once: not below when the header carries them.
    /// </summary>
    private LyraDataGridBarExport FooterAsked =>
        grid.ShowFooterBar || (grid.ShowHeaderBar && grid.HeaderBarExport is null)
            ? grid.FooterBarExport ?? (HeaderAsked == LyraDataGridBarExport.None ? LyraDataGridBarExport.End : LyraDataGridBarExport.None)
            : LyraDataGridBarExport.None;

    /// <summary>The formats switched on, in the order of their buttons.</summary>
    private IEnumerable<LyraTableExportFormat> Asked()
    {
        var asked = new List<LyraTableExportFormat>(4);
        if (grid.ExportMarkdown) asked.Add(LyraTableExportFormat.Markdown);
        if (grid.ExportCsv) asked.Add(LyraTableExportFormat.Csv);
        if (grid.ExportExcel) asked.Add(LyraTableExportFormat.Excel);
        if (grid.ExportPdf) asked.Add(LyraTableExportFormat.Pdf);
        return asked;
    }

    /// <summary>
    /// The formats asked for that somebody can write, once each, in their order. A grid whose bars carry
    /// no export button, the usual case, does not even look for the exporter.
    /// </summary>
    internal IReadOnlyList<LyraTableExportFormat> Formats =>
        (HeaderAsked != LyraDataGridBarExport.None || FooterAsked != LyraDataGridBarExport.None) && Exporter is { } exporter
            ? Asked().Where(exporter.Supports).ToArray()
            : [];

    /// <summary>Where the header bar carries the export buttons: nowhere when no format can be written.</summary>
    internal LyraDataGridBarExport HeaderSide => Formats.Count > 0 ? HeaderAsked : LyraDataGridBarExport.None;

    /// <summary>Where the footer bar carries the export buttons: nowhere when no format can be written.</summary>
    internal LyraDataGridBarExport FooterSide => Formats.Count > 0 ? FooterAsked : LyraDataGridBarExport.None;

    /// <summary>
    /// The header bar is shown when asked, or to carry the column chooser. Asked for, but with no side of its
    /// own, no content and its buttons gone below, it would be an empty band: it is not drawn.
    /// </summary>
    internal bool ShowHeaderBar => grid.Chooser.Shown
        || (grid.ShowHeaderBar && (grid.HeaderBarExport is not null || grid.HeaderBarContent is not null || HeaderSide != LyraDataGridBarExport.None));

    /// <summary>The footer bar is shown when asked, or to carry the export buttons.</summary>
    internal bool ShowFooterBar => grid.ShowFooterBar || FooterSide != LyraDataGridBarExport.None;

    internal string FormatName(LyraTableExportFormat format) => grid.Text($"GridExportFormat{format}");

    /// <summary>
    /// The visible text of an export button (a format's name, "Cancel"): a span when <c>ShowExportButtonText</c>
    /// asks, else null, and the button is then its icon alone.
    /// </summary>
    internal RenderFragment? VisibleText(string text) => grid.ShowExportButtonText
        ? builder =>
        {
            builder.OpenElement(0, "span");
            builder.AddContent(1, text);
            builder.CloseElement();
        }
    : null;

    /// <summary>The name and tooltip of a format's button: "Export as Markdown".</summary>
    internal string ButtonLabel(LyraTableExportFormat format) => grid.Text("GridExportAs", FormatName(format));

    /// <summary>The variant of a format's button: the host's choice (<c>ExportVariants</c>), else Secondary.</summary>
    internal LyraButtonVariant VariantOf(LyraTableExportFormat format) =>
        grid.ExportVariants is { } variants && variants.TryGetValue(format, out var variant) ? variant : LyraButtonVariant.Secondary;

    /// <summary>The file icon of a format's button.</summary>
    internal static LyraIconName IconOf(LyraTableExportFormat format) => format switch
    {
        LyraTableExportFormat.Markdown => LyraIconName.FileMd,
        LyraTableExportFormat.Csv => LyraIconName.FileCsv,
        LyraTableExportFormat.Excel => LyraIconName.FileXls,
        LyraTableExportFormat.Pdf => LyraIconName.FilePdf,
        _ => LyraIconName.Download
    };

    /// <summary>
    /// The columns an export writes: the visible ones that read a value, unless they opted out, in the reader's order,
    /// plus the export-only ones, each placed after the nearest column declared before it that is written.
    /// </summary>
    internal IReadOnlyList<LyraDataGridColumnDefinition<TItem>> Columns()
    {
        static bool Writes(LyraDataGridColumnDefinition<TItem> column) =>
            column.Exportable && (column.ExportValue is not null || column.HasValueSource);

        var written = grid.ColumnSet.VisibleColumns.Where(Writes).ToList();
        var declared = grid.ColumnSet.Declared;
        if (!declared.Any(column => column.ExportOnly))
        {
            return written;
        }

        for (var index = 0; index < declared.Count; index++)
        {
            if (!declared[index].ExportOnly || !Writes(declared[index]))
            {
                continue;
            }

            var at = 0;
            for (var before = index - 1; before >= 0; before--)
            {
                var position = written.IndexOf(declared[before]);
                if (position >= 0)
                {
                    at = position + 1;
                    break;
                }
            }

            written.Insert(at, declared[index]);
        }

        return written;
    }

    /// <summary>Reads the rows, writes the file and hands it to the browser. One export at a time.</summary>
    internal async Task RunAsync(LyraTableExportFormat format)
    {
        if (Running is not null || NothingToExport || Exporter is not { } exporter)
        {
            return;
        }

        Running = format;
        Failed = false;
        Notice = null;
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        var token = cancellation.Token;
        LyraTableExportDocument? delivered = null;
        try
        {
            // Stopped by its token (cancelled by the reader, or the grid left the page): no file and nothing to report.
            var (completed, document) = await CancellableOperation.RunAsync(
                cancel => DownloadAsync(exporter, format, cancel), token);
            if (completed)
            {
                Notice = NoticeOf(document);
                delivered = document;
            }
        }
        catch (Exception exception)
        {
            Failed = true;
            await grid.OnExportError.InvokeAsync(exception);
        }
        finally
        {
            _cancellation = null;
            Running = null;
        }

        // Outside the try: the file is already with the browser, so an exception of the host's handler
        // must not report the export as failed. It propagates to the caller like any event handler's.
        if (delivered is not null)
        {
            await grid.OnExport.InvokeAsync(delivered);
        }
    }

    internal void Cancel() => _cancellation?.Cancel();

    /// <summary>Builds the document, renders it in <paramref name="format"/> and hands the file to the browser.</summary>
    /// <returns>The document the file was written from.</returns>
    private async Task<LyraTableExportDocument> DownloadAsync(LyraTableExporter exporter, LyraTableExportFormat format, CancellationToken token)
    {
        var document = await BuildDocumentAsync(token);
        var file = await exporter.RenderAsync(document, format, token);
        _module ??= await LyraScriptModule.ImportAsync(grid.JavaScript, LyraModules.DocumentEditor, token);
        await _module.InvokeVoidAsync("download", token, FileName(document.GeneratedAt, file.Extension), file.ContentType, file.Content.ToArray());
        return document;
    }

    /// <summary>How long the copy button says "Copied" or "Copy failed".</summary>
    internal static readonly TimeSpan CopiedFeedbackDuration = TimeSpan.FromSeconds(2);

    /// <summary>The Markdown document is being built for the clipboard.</summary>
    internal bool Copying { get; private set; }

    /// <summary>Whether the last copy reached the clipboard, while its feedback lasts; null when idle.</summary>
    internal bool? CopyResult => _clipboard?.Result;

    /// <summary>The rows an export would read now: the local filtered set, or the total a remote grid announces.</summary>
    private int RowCount => grid.Load is null ? grid.View.VirtualLocalItems.Count : grid.View.TotalCount;

    /// <summary>
    /// The copy button is offered: beside a Markdown export button, when the rows are known and at most
    /// <c>CopyMaxRows</c>. A remote grid that announces no total offers none.
    /// </summary>
    internal bool CopyOffered => grid.CopyMaxRows > 0 && Formats.Contains(LyraTableExportFormat.Markdown)
        && RowCount is > 0 and var count && count <= grid.CopyMaxRows;

    /// <summary>"Copy as Markdown", then "Copied" or "Copy failed" while the feedback lasts.</summary>
    internal string CopyLabel => CopyResult switch
    {
        true => grid.Text("CopyButtonCopied"),
        false => grid.Text("CodeBlockCopyFailed"),
        null => grid.Text("GridExportCopy")
    };

    /// <summary>
    /// Puts the Markdown document of the rows on the clipboard, the one the <c>.md</c> file holds, without a
    /// download. Never while an export or another copy runs.
    /// </summary>
    internal async Task CopyAsync()
    {
        if (_lifetime.IsCancellationRequested || Running is not null || Copying || !CopyOffered || Exporter is not { } exporter)
        {
            return;
        }

        Copying = true;
        Failed = false;
        Notice = null;
        var lifetime = _lifetime.Token;
        string markdown;
        try
        {
            // Stopped by the grid leaving the page: nothing to copy and nothing to report.
            var (completed, document) = await CancellableOperation.RunAsync(BuildDocumentAsync, lifetime);
            if (!completed || lifetime.IsCancellationRequested)
            {
                Copying = false;
                return;
            }

            markdown = exporter.ToMarkdown(document);
        }
        catch (Exception exception)
        {
            Copying = false;
            Failed = true;
            await grid.OnExportError.InvokeAsync(exception);
            return;
        }

        try
        {
            _clipboard ??= new LyraClipboardCopy(grid.JavaScript, grid.RenderLaterAsync);
            await _clipboard.CopyAsync(markdown, CopiedFeedbackDuration, grid.TimeSource);
        }
        finally
        {
            Copying = false;
        }
    }

    /// <summary>Every row the current filters and sorts select, up to the row limit, as a neutral document.</summary>
    internal async Task<LyraTableExportDocument> BuildDocumentAsync(CancellationToken cancellationToken)
    {
        var columns = Columns();
        if (columns.Count == 0)
        {
            throw new InvalidOperationException("LyraDataGrid has no column to export: every visible column is a template without Value, Property or ExportValue.");
        }

        var limit = Math.Max(1, grid.ExportRowLimit);
        var read = await ReadRowsAsync(limit, cancellationToken);
        var rows = read.Rows.Select(item => (IReadOnlyList<LyraTableExportCell>)columns.Select(column => CellOf(column, item)).ToArray()).ToArray();
        return new LyraTableExportDocument
        {
            Title = Title(),
            Fields = [.. grid.ExportFields, .. FilterFields()],
            Columns = [.. columns.Select((column, index) => new LyraTableExportColumn(column.Title, KindOf(column, rows, index)))],
            Rows = rows,
            GeneratedAt = grid.Now(),
            TotalCount = read.TotalCount,
            RowLimit = limit,
            TotalIsLowerBound = read.TotalIsLowerBound,
            Culture = CultureInfo.CurrentCulture.Name
        };
    }

    private Task<TableExportRows<TItem>> ReadRowsAsync(int limit, CancellationToken cancellationToken)
    {
        if ((grid.ExportLoad ?? grid.Load) is not { } loader)
        {
            // The whole filtered and sorted local set, whatever page or window is on screen.
            var all = grid.View.VirtualLocalItems;
            return Task.FromResult(new TableExportRows<TItem>(all.Take(limit).ToArray(), all.Count, false));
        }

        var sorts = grid.Query.CurrentSorts();
        var filters = grid.Query.CurrentFilters();
        return TableExportReader.ReadAsync(
            // WaitAsync: a cancelled export stops being awaited even when the loader ignores its token.
            (page, pageSize, token) => loader(new LyraDataGridLoadRequest(page, pageSize, sorts, filters, token)).WaitAsync(token),
            limit, PageSize, grid.KeyOf, cancellationToken);
    }

    private string Title() =>
        !string.IsNullOrWhiteSpace(grid.ExportTitle) ? grid.ExportTitle
        : !string.IsNullOrWhiteSpace(grid.Caption) ? grid.Caption
        : grid.Text("GridExportBar");

    /// <summary>One header line per active column filter, so the file says which rows it answers to.</summary>
    private IEnumerable<LyraTableExportField> FilterFields() => grid.ColumnSet.EffectiveColumns
        .Where(grid.Query.HasActiveFilter)
        .Select(column => new LyraTableExportField(grid.Text("GridFilterColumn", column.Title), grid.FilterEditor.FilterSummary(column)));

    // The host's name as given; else what the table holds, from its export title or caption.
    private string FileName(DateTimeOffset generatedAt, string extension) => ExportFileName.Stamp(
        !string.IsNullOrWhiteSpace(grid.ExportFileName) ? grid.ExportFileName
            : ExportFileName.Slug(!string.IsNullOrWhiteSpace(grid.ExportTitle) ? grid.ExportTitle : grid.Caption),
        generatedAt, extension);

    private string? NoticeOf(LyraTableExportDocument document)
    {
        static PluralCount Count(int value) => new(value, "N0");
        if (document.TotalIsLowerBound)
        {
            return grid.Text("MarkdownExportLimitReachedWithoutTotal", Count(document.RowLimit));
        }

        if (document.IsComplete)
        {
            return null;
        }

        return document.Truncated
            ? grid.Text("MarkdownExportTruncated", Count(document.RowCount), Count(document.TotalCount), Count(document.RowLimit))
            : grid.Text("MarkdownExportIncomplete", Count(document.RowCount), Count(document.TotalCount));
    }

    private static LyraTableExportCell CellOf(LyraDataGridColumnDefinition<TItem> column, TItem item)
    {
        var value = (column.ExportValue ?? column.Value)(item);
        var text = GridCellFormat.Text(value, column.FormatString);
        return Typed(text, value);
    }

    /// <summary>The cell of a value with its text, carrying the value itself when a sheet can type it.</summary>
    private static LyraTableExportCell Typed(string text, object? value) => value switch
    {
        bool boolean => new LyraTableExportCell(text) { Boolean = boolean },
        DateTimeOffset date => new LyraTableExportCell(text) { Date = date },
        DateTime date => new LyraTableExportCell(text) { Date = OffsetOf(date) },
        DateOnly date => new LyraTableExportCell(text) { Date = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)) },
        sbyte or byte or short or ushort or int or uint or long or ulong or decimal => new LyraTableExportCell(text) { Number = Convert.ToDecimal(value, CultureInfo.InvariantCulture) },
        float or double => FromDouble(text, Convert.ToDouble(value, CultureInfo.InvariantCulture)),
        _ => new LyraTableExportCell(text)
    };

    // An unspecified time is written as it is, without shifting it by the machine's zone.
    private static DateTimeOffset OffsetOf(DateTime date) =>
        date.Kind == DateTimeKind.Local ? new DateTimeOffset(date) : new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Utc));

    // A value a decimal cannot hold (NaN, an infinity, a magnitude out of range) stays a text.
    private static LyraTableExportCell FromDouble(string text, double number) =>
        double.IsFinite(number) && Math.Abs(number) < (double)decimal.MaxValue
            ? new LyraTableExportCell(text) { Number = (decimal)number }
            : new LyraTableExportCell(text);

    /// <summary>
    /// What a column holds: the one kind its filled cells share, or text when they differ. A column with
    /// no filled cell takes the kind of the property it reads.
    /// </summary>
    private static LyraTableExportValueKind KindOf(LyraDataGridColumnDefinition<TItem> column, IReadOnlyList<IReadOnlyList<LyraTableExportCell>> rows, int index)
    {
        var kinds = rows.Select(row => row[index]).Where(cell => cell.Text.Length > 0).Select(KindOf).Distinct().Take(2).ToArray();
        return kinds.Length switch
        {
            1 => kinds[0],
            0 => KindOf(column.ExportValue is null ? column.ValueType : null),
            _ => LyraTableExportValueKind.Text
        };
    }

    private static LyraTableExportValueKind KindOf(LyraTableExportCell cell) =>
        cell.Number is not null ? LyraTableExportValueKind.Number
        : cell.Date is not null ? LyraTableExportValueKind.Date
        : cell.Boolean is not null ? LyraTableExportValueKind.Boolean
        : LyraTableExportValueKind.Text;

    private static LyraTableExportValueKind KindOf(Type? type) => Type.GetTypeCode(type) switch
    {
        TypeCode.Boolean => LyraTableExportValueKind.Boolean,
        TypeCode.DateTime => LyraTableExportValueKind.Date,
        >= TypeCode.SByte and <= TypeCode.Decimal when type is { IsEnum: false } => LyraTableExportValueKind.Number,
        _ => type == typeof(DateTimeOffset) || type == typeof(DateOnly) ? LyraTableExportValueKind.Date : LyraTableExportValueKind.Text
    };

    public async ValueTask DisposeAsync()
    {
        if (_lifetime.IsCancellationRequested)
        {
            // Already released: a second disposal has nothing left to do.
            return;
        }

        _cancellation?.Cancel();
        await _lifetime.CancelAsync();
        _lifetime.Dispose();
        if (_clipboard is not null)
        {
            await _clipboard.DisposeAsync();
        }

        if (_module is not null)
        {
            // A lost circuit ends the call here: the circuit is already gone, and the module with it.
            _ = await ScriptCall.ReleaseAsync(async () =>
            {
                await _module.DisposeAsync();
            });
        }
    }
}
