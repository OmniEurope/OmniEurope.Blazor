using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// The Markdown table export: every announced row read through the page provider (not the page on
/// screen), a header that says what the rows answer to and whether the table holds all of them, and
/// cells that stay on their table row.
/// </summary>
public sealed class MarkdownTableExportTests : OmniBunitContext
{
    private const string DownloadModulePath = OmniModules.DocumentEditor;
    private static readonly DateTimeOffset Now = new(2026, 9, 26, 14, 5, 9, TimeSpan.Zero);

    private sealed record Row(int Id, string Name, string? Note = null);

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    public MarkdownTableExportTests() => Services.AddSingleton<TimeProvider>(new FixedClock());

    private OmniTableExporter Exporter => Services.GetRequiredService<OmniTableExporter>();

    /// <summary>A source of <paramref name="count"/> rows served by pages, recording every page asked for.</summary>
    private static OmniTableExport<Row> Export(int count, List<OmniTableExportPageRequest> requests,
        int rowLimit = 5000, int pageSize = 200, int? announced = null) => new()
    {
        Title = "Erreurs de Boutique",
        Columns = [new("Id", row => row.Id.ToString(CultureInfo.InvariantCulture)), new("Nom", row => row.Name), new("Note", row => row.Note)],
        Fields = [new("Période", "dernières 24 heures"), new("Filtres", "aucun")],
        RowLimit = rowLimit,
        PageSize = pageSize,
        LoadPage = request =>
        {
            requests.Add(request);
            var items = Enumerable.Range(request.Skip + 1, Math.Max(0, Math.Min(request.PageSize, count - request.Skip)))
                .Select(id => new Row(id, $"ligne {id}"))
                .ToList();
            return Task.FromResult(new OmniDataGridResult<Row>(items, announced ?? count));
        }
    };

    private static int TableRows(string markdown) =>
        markdown.Split('\n').Count(line => line.StartsWith("| ", StringComparison.Ordinal)
            && !line.StartsWith("| Id", StringComparison.Ordinal) && !line.StartsWith("| ---", StringComparison.Ordinal));

    [Fact]
    public async Task Export_ReadsEveryAnnouncedPage_AndWritesTheHeader()
    {
        var requests = new List<OmniTableExportPageRequest>();

        var document = await Exporter.ReadAsync(Export(450, requests), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal([1, 2, 3], requests.Select(request => request.Page));
        Assert.All(requests, request => Assert.Equal(200, request.PageSize));
        Assert.Equal(450, document.RowCount);
        Assert.Equal(450, document.TotalCount);
        Assert.True(document.IsComplete);
        Assert.False(document.Truncated);
        Assert.Equal(Now, document.GeneratedAt);
        var markdown = Exporter.ToMarkdown(document);
        Assert.StartsWith("# Erreurs de Boutique\n", markdown.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("- Période : dernières 24 heures", markdown, StringComparison.Ordinal);
        Assert.Contains("- Filtres : aucun", markdown, StringComparison.Ordinal);
        Assert.Contains("- Limite : 5 000 lignes au plus", markdown, StringComparison.Ordinal);
        Assert.Contains("- Généré le (UTC) : 2026-09-26T14:05:09Z", markdown, StringComparison.Ordinal);
        Assert.Contains("- Lignes exportées : 450 sur 450 annoncées", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("> ", markdown, StringComparison.Ordinal);
        Assert.Contains("| Id | Nom | Note |", markdown, StringComparison.Ordinal);
        Assert.Contains("| --- | --- | --- |", markdown, StringComparison.Ordinal);
        Assert.Contains("| 1 | ligne 1 |  |", markdown, StringComparison.Ordinal);
        Assert.Contains("| 450 | ligne 450 |  |", markdown, StringComparison.Ordinal);
        Assert.Equal(450, TableRows(markdown));
    }

    [Fact]
    public async Task Export_WithTheLargestRowLimit_StillReadsEveryPage()
    {
        var requests = new List<OmniTableExportPageRequest>();

        // int.MaxValue stands for "no limit": the count of pages must not overflow into zero pages.
        var document = await Exporter.ReadAsync(Export(450, requests, rowLimit: int.MaxValue), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal([1, 2, 3], requests.Select(request => request.Page));
        Assert.Equal(450, document.RowCount);
        Assert.True(document.IsComplete);
    }

    [Fact]
    public async Task Export_BeyondTheLimit_StopsAtIt_AndSaysItIsTruncated()
    {
        var requests = new List<OmniTableExportPageRequest>();

        var document = await Exporter.ReadAsync(Export(12, requests, rowLimit: 5, pageSize: 2), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal([1, 2, 3], requests.Select(request => request.Page));
        Assert.Equal(5, document.RowCount);
        Assert.Equal(12, document.TotalCount);
        Assert.True(document.Truncated);
        Assert.False(document.IsComplete);
        Assert.Contains("- Lignes exportées : 5 sur 12 annoncées", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Contains("> Export tronqué : 5 lignes exportées sur 12, la limite de 5 lignes est atteinte.", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Equal(5, TableRows(Exporter.ToMarkdown(document)));
    }

    [Fact]
    public async Task Export_ASourceThatAnnouncesFewerRowsThanItReturns_IsCountedWhileRead()
    {
        var requests = new List<OmniTableExportPageRequest>();

        var document = await Exporter.ReadAsync(Export(25, requests, pageSize: 10, announced: 0), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal([1, 2, 3], requests.Select(request => request.Page));
        Assert.Equal(25, document.RowCount);
        Assert.Equal(25, document.TotalCount);
        Assert.True(document.IsComplete);
        Assert.Contains("- Lignes exportées : 25 sur 25 annoncées", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Equal(25, TableRows(Exporter.ToMarkdown(document)));
    }

    [Fact]
    public async Task Export_ASourceWithoutTotalThatFillsTheLimit_SaysAtLeast_NotExactlyTheLimit()
    {
        var requests = new List<OmniTableExportPageRequest>();

        // 30 rows, no usable total, a limit of 10 reached on a full page: rows 11 to 30 were never read.
        var document = await Exporter.ReadAsync(Export(30, requests, rowLimit: 10, pageSize: 5, announced: 0), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal([1, 2], requests.Select(request => request.Page));
        Assert.Equal(10, document.RowCount);
        Assert.Equal(10, document.TotalCount);
        Assert.True(document.TotalIsLowerBound);
        Assert.False(document.Truncated);
        Assert.False(document.IsComplete);
        Assert.DoesNotContain("10 sur 10 annoncées", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Contains("- Lignes exportées : 10 sur au moins 10", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Contains("> Export limité : la limite de 10 lignes est atteinte et la source n'annonce pas de total, d'autres lignes peuvent exister.",
            Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Equal(10, TableRows(Exporter.ToMarkdown(document)));
    }

    [Fact]
    public async Task Export_ASourceWithoutTotalReadPastTheLimit_KeepsTheRowsItSawAsTheLowerBound()
    {
        var requests = new List<OmniTableExportPageRequest>();

        // A limit of 5 read by pages of 2: the third page brings a sixth row, which proves the source
        // holds more rows than the limit.
        var document = await Exporter.ReadAsync(Export(30, requests, rowLimit: 5, pageSize: 2, announced: 0), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(5, document.RowCount);
        Assert.Equal(6, document.TotalCount);
        Assert.True(document.TotalIsLowerBound);
        Assert.True(document.Truncated);
        Assert.False(document.IsComplete);
        Assert.Contains("- Lignes exportées : 5 sur au moins 6", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.Equal(5, TableRows(Exporter.ToMarkdown(document)));
    }

    [Fact]
    public async Task Export_ASourceWithoutTotalEndingOnAShortPage_KeepsAnExactTotal()
    {
        var requests = new List<OmniTableExportPageRequest>();

        var document = await Exporter.ReadAsync(Export(8, requests, rowLimit: 10, pageSize: 5, announced: 0), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(8, document.TotalCount);
        Assert.False(document.TotalIsLowerBound);
        Assert.True(document.IsComplete);
        Assert.Contains("- Lignes exportées : 8 sur 8 annoncées", Exporter.ToMarkdown(document), StringComparison.Ordinal);
        Assert.DoesNotContain("> ", Exporter.ToMarkdown(document), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_FewerRowsThanAnnouncedUnderTheLimit_SaysTheDataChanged()
    {
        var requests = new List<OmniTableExportPageRequest>();

        var document = await Exporter.ReadAsync(Export(3, requests, announced: 4), Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(3, document.RowCount);
        Assert.False(document.Truncated);
        Assert.Contains("> Export incomplet : 3 lignes exportées sur 4 annoncées", Exporter.ToMarkdown(document), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_WithARowKey_WritesARowReadTwiceOnce()
    {
        var export = Export(0, []) with
        {
            PageSize = 2,
            RowKey = row => row.Id,
            // Data that grows while it is read: the second page repeats row 2.
            LoadPage = request => Task.FromResult(new OmniDataGridResult<Row>(
                request.Page switch
                {
                    1 => [new(1, "a"), new(2, "b")],
                    2 => [new(2, "b"), new(3, "c")],
                    _ => []
                }, 4))
        };

        var document = await Exporter.ReadAsync(export, Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(3, TableRows(Exporter.ToMarkdown(document)));
        Assert.Contains("> Export incomplet : 3 lignes exportées sur 4 annoncées", Exporter.ToMarkdown(document), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_APageThatFails_ProducesNoDocument()
    {
        var export = Export(0, []) with
        {
            PageSize = 2,
            LoadPage = request => request.Page == 1
                ? Task.FromResult(new OmniDataGridResult<Row>([new(1, "a"), new(2, "b")], 4))
                : throw new HttpRequestException("page 2")
        };

        await Assert.ThrowsAsync<HttpRequestException>(() => Exporter.ReadAsync(export, Xunit.TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ToMarkdown_EscapesPipesAndLineBreaks_AndKeepsTheHeaderOnOneLine()
    {
        var export = Export(0, []) with
        {
            Title = "Titre\nsur deux lignes",
            Fields = [new("Recherche", "a|b\r\nc")],
            LoadPage = _ => Task.FromResult(new OmniDataGridResult<Row>([new Row(7, "x|y", "un\ndeux\rtrois\r\nquatre")], 1))
        };

        var markdown = Exporter.ToMarkdown(await Exporter.ReadAsync(export, Xunit.TestContext.Current.CancellationToken));

        Assert.Contains("# Titre sur deux lignes", markdown, StringComparison.Ordinal);
        // A header value is escaped like a cell: its pipe is literal text, not a table separator.
        Assert.Contains("- Recherche : a\\|b c", markdown, StringComparison.Ordinal);
        Assert.Contains("| 7 | x\\|y | un<br>deux<br>trois<br>quatre |", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public void EscapeCell_AnEscapedPipeInTheData_StaysOneCellWithItsLiteralText()
    {
        // The backslash is doubled before the pipe is escaped: "a\\\|b" reads back as the text a\|b in one cell,
        // where the old "a\\|b" was an escaped backslash followed by a real cell separator.
        Assert.Equal("a\\\\\\|b", OmniTableExporter.EscapeCell("a\\|b"));
    }

    [Fact]
    public void EscapeCell_RawHtmlInTheData_IsInert_AndALineBreakStaysARealBr()
    {
        var cell = OmniTableExporter.EscapeCell("<img src=x onerror=alert(1)>\n<script>x</script>");

        Assert.DoesNotContain("<img", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("<script", cell, StringComparison.Ordinal);
        Assert.Equal("&lt;img src=x onerror=alert\\(1\\)&gt;<br>&lt;script&gt;x&lt;/script&gt;", cell);
        Assert.Equal("&lt;https://exemple.eu&gt;", OmniTableExporter.EscapeCell("<https://exemple.eu>"));
    }

    [Fact]
    public void EscapeCell_MarkdownLinksImagesEmphasisAndCode_AreNotActive()
    {
        Assert.Equal("\\[x\\]\\(javascript:alert\\(1\\)\\)", OmniTableExporter.EscapeCell("[x](javascript:alert(1))"));
        Assert.Equal("\\!\\[\\]\\(https://exemple.eu/p.png\\)", OmniTableExporter.EscapeCell("![](https://exemple.eu/p.png)"));
        Assert.Equal("\\*gras\\* \\_ital\\_ \\`code\\` \\~\\~barré\\~\\~ \\# titre", OmniTableExporter.EscapeCell("*gras* _ital_ `code` ~~barré~~ # titre"));
    }

    [Fact]
    public void EscapeCell_AnAmpersand_IsWrittenAsItsReference_SoAnEntityOfTheDataReadsBackAsTyped()
    {
        Assert.Equal("R&amp;D &amp;lt;", OmniTableExporter.EscapeCell("R&D &lt;"));
        Assert.Equal("un<br>deux<br>trois<br>quatre", OmniTableExporter.EscapeCell("un\r\ndeux\ntrois\rquatre"));
        Assert.Equal("fin<br>", OmniTableExporter.EscapeCell("fin\r"));
    }

    [Fact]
    public void EscapeInline_StaysOnOneLine_AndOpensNoBlockAtTheStartOfALine()
    {
        Assert.Equal("a\\|b c &lt;b&gt; d e", OmniTableExporter.EscapeInline("a|b\r\nc <b>\nd\re"));
        Assert.Equal("\\- liste", OmniTableExporter.EscapeInline("- liste"));
        Assert.Equal("  \\+ liste", OmniTableExporter.EscapeInline("  + liste"));
        Assert.Equal("\\=== souligné", OmniTableExporter.EscapeInline("=== souligné"));
        Assert.Equal("12\\. ordonnée", OmniTableExporter.EscapeInline("12. ordonnée"));
        Assert.Equal("\\# titre", OmniTableExporter.EscapeInline("# titre"));
        // Digits not followed by a dot, a dot without digits, and a dash inside the text open nothing.
        Assert.Equal("2026-09-26", OmniTableExporter.EscapeInline("2026-09-26"));
        Assert.Equal("42", OmniTableExporter.EscapeInline("42"));
        Assert.Equal(". point", OmniTableExporter.EscapeInline(". point"));
        Assert.Equal("   ", OmniTableExporter.EscapeInline("   "));
        // A cell never starts a line: its leading dash stays as is.
        Assert.Equal("- x", OmniTableExporter.EscapeCell("- x"));
    }

    [Fact]
    public async Task ToMarkdown_HostileData_LeavesNoActiveHtmlOrLinkInTheDocument()
    {
        var export = Export(0, []) with
        {
            Title = "<script>alert(1)</script>",
            Fields = [new("[lien](javascript:x)", "<img src=x onerror=y>")],
            EmptyText = null,
            LoadPage = _ => Task.FromResult(new OmniDataGridResult<Row>([new Row(1, "[x](javascript:alert(1))", "<img src=x onerror=alert(1)>")], 1))
        };

        var markdown = Exporter.ToMarkdown(await Exporter.ReadAsync(export, Xunit.TestContext.Current.CancellationToken));

        Assert.DoesNotContain("<script", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("<img", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("](javascript", markdown, StringComparison.Ordinal);
        Assert.Contains("# &lt;script&gt;alert\\(1\\)&lt;/script&gt;", markdown, StringComparison.Ordinal);
        Assert.Contains("| 1 | \\[x\\]\\(javascript:alert\\(1\\)\\) | &lt;img src=x onerror=alert\\(1\\)&gt; |", markdown, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ToMarkdown_WithoutRows_WritesTheHeaderAndTheEmptyText()
    {
        var cancellation = Xunit.TestContext.Current.CancellationToken;
        var markdown = Exporter.ToMarkdown(await Exporter.ReadAsync(Export(0, []), cancellation));

        Assert.Contains("- Lignes exportées : 0 sur 0 annoncées", markdown, StringComparison.Ordinal);
        Assert.Contains("Aucune ligne.", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("| --- |", markdown, StringComparison.Ordinal);
        Assert.Contains("Rien à signaler.",
            Exporter.ToMarkdown(await Exporter.ReadAsync(Export(0, []) with { EmptyText = "Rien à signaler." }, cancellation)),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_RejectsAnExportWithoutColumns()
    {
        var export = Export(1, []) with { Columns = [] };

        await Assert.ThrowsAsync<ArgumentException>(() => Exporter.ReadAsync(export, Xunit.TestContext.Current.CancellationToken));
    }
    [Fact]
    public async Task ReadAsync_RejectsARowLimitOrAPageSizeBelowOne_AndMissingParts()
    {
        var cancellation = Xunit.TestContext.Current.CancellationToken;

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Exporter.ReadAsync(Export(1, []) with { RowLimit = 0 }, cancellation));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Exporter.ReadAsync(Export(1, []) with { PageSize = 0 }, cancellation));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Exporter.ReadAsync<Row>(null!, cancellation));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Exporter.ReadAsync(Export(1, []) with { Columns = null! }, cancellation));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Exporter.ReadAsync(Export(1, []) with { LoadPage = null! }, cancellation));
    }

    [Fact]
    public void ToMarkdown_RejectsADocumentWithoutColumns()
    {
        var document = new OmniTableExportDocument { Title = "t", Columns = [], Rows = [] };

        Assert.Throws<ArgumentException>(() => Exporter.ToMarkdown(document));
        Assert.Throws<ArgumentNullException>(() => Exporter.ToMarkdown(null!));
    }

    [Fact]
    public async Task ReadAsync_ProducesTheDocumentEveryFormatWrites_Markdown_AsOneOfThem()
    {
        var cancellation = Xunit.TestContext.Current.CancellationToken;
        var requests = new List<OmniTableExportPageRequest>();

        var document = await Exporter.ReadAsync(Export(3, requests), cancellation);

        Assert.Equal(["Id", "Nom", "Note"], document.Columns.Select(column => column.Title));
        Assert.All(document.Columns, column => Assert.Equal(OmniTableExportValueKind.Text, column.Kind));
        Assert.Equal(Now, document.GeneratedAt);
        Assert.Equal(CultureInfo.CurrentCulture.Name, document.Culture);
        Assert.Equal(5000, document.RowLimit);
        Assert.Equal(["Période", "Filtres"], document.Fields.Select(field => field.Label));
        var markdown = await Exporter.RenderAsync(document, OmniTableExportFormat.Markdown, cancellation);
        Assert.Equal("md", markdown.Extension);
        Assert.Equal(Exporter.ToMarkdown(document), System.Text.Encoding.UTF8.GetString(markdown.Content.Span));
        var csv = await Exporter.RenderAsync(document, OmniTableExportFormat.Csv, cancellation);
        Assert.Equal("csv", csv.Extension);
        Assert.Contains("ligne 3", System.Text.Encoding.UTF8.GetString(csv.Content.Span), StringComparison.Ordinal);
    }

    /// <summary>Sets up the download script, whose <c>download</c> succeeds.</summary>
    private BunitJSModuleInterop SetupDownload()
    {
        var module = JSInterop.SetupModule(DownloadModulePath);
        module.SetupVoid("download", _ => true).SetVoidResult();
        return module;
    }

    [Fact]
    public void Button_DownloadsTheWholeExport_StampedWithTheGenerationTime()
    {
        var module = SetupDownload();
        var requests = new List<OmniTableExportPageRequest>();
        OmniTableExportDocument? exported = null;
        var button = Render<OmniMarkdownExportButton<Row>>(parameters => parameters
            .Add(component => component.Export, () => Export(250, requests))
            .Add(component => component.FileName, "erreurs-app3")
            .Add(component => component.OnExport, document => exported = document));

        Assert.Contains("Exporter en .md", button.Markup, StringComparison.Ordinal);
        button.Find("button").Click();

        var download = Assert.Single(module.Invocations["download"]);
        Assert.Equal("erreurs-app3-2026-09-26-1405.md", download.Arguments[0]);
        Assert.Equal("text/markdown;charset=utf-8", download.Arguments[1]);
        Assert.Equal(250, TableRows(System.Text.Encoding.UTF8.GetString((byte[])download.Arguments[2]!)));
        Assert.Equal(2, requests.Count);
        Assert.NotNull(exported);
        Assert.Null(button.Find("button").GetAttribute("aria-busy"));
    }

    [Fact]
    public void Button_WhenAPageFails_DownloadsNothing_AndReportsTheError()
    {
        var module = SetupDownload();
        Exception? error = null;
        var button = Render<OmniMarkdownExportButton<Row>>(parameters => parameters
            .Add(component => component.Export, () => Export(0, []) with { LoadPage = _ => throw new HttpRequestException("down") })
            .Add(component => component.Text, "Exporter les erreurs")
            .Add(component => component.OnExportError, exception => error = exception));

        Assert.Contains("Exporter les erreurs", button.Markup, StringComparison.Ordinal);
        button.Find("button").Click();

        Assert.IsType<HttpRequestException>(error);
        Assert.Empty(module.Invocations["download"]);
        Assert.Null(button.Find("button").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task Button_AHandlerOfOnExportThatThrows_IsNotReportedAsAFailedExport()
    {
        var module = SetupDownload();
        Exception? error = null;
        var button = Render<OmniMarkdownExportButton<Row>>(parameters => parameters
            .Add(component => component.Export, () => Export(3, []))
            .Add(component => component.OnExport, _ => throw new InvalidOperationException("host handler failed"))
            .Add(component => component.OnExportError, exception => error = exception));

        // The file is already with the browser: the host's exception reaches the caller, not OnExportError.
        await Assert.ThrowsAsync<InvalidOperationException>(() => button.Find("button").ClickAsync(new()));

        Assert.Single(module.Invocations["download"]);
        Assert.Null(error);
    }

    [Fact]
    public void Button_WhileReading_IsBusyNotDisabled()
    {
        var pending = new TaskCompletionSource<OmniDataGridResult<Row>>();
        var button = Render<OmniMarkdownExportButton<Row>>(parameters => parameters
            .Add(component => component.Export, () => Export(0, []) with { LoadPage = _ => pending.Task }));

        button.Find("button").Click();

        var busy = button.Find("button");
        Assert.Equal("true", busy.GetAttribute("aria-busy"));
        Assert.Contains("omni-busy", busy.ClassList);
        Assert.False(busy.HasAttribute("disabled"));
        pending.SetResult(new OmniDataGridResult<Row>([], 0));
        // The rest of the export (document, script import, download) comes back to the renderer on its own: on a
        // loaded machine that takes longer than bUnit's default wait, which once ran out in a full suite.
        button.WaitForAssertion(() => Assert.Null(button.Find("button").GetAttribute("aria-busy")), TimeSpan.FromSeconds(10));
    }
}
