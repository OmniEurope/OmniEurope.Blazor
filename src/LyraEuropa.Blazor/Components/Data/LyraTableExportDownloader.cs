namespace LyraEuropa.Blazor.Components;

/// <summary>
/// Writes a table the host built itself (an income statement, a balance sheet, any <see cref="LyraTableExportDocument"/>)
/// in a format and hands the file to the browser, as a grid's export bar does. Registered per scope by
/// <c>AddLyraEuropaBlazor</c>; inject it in a component.
/// </summary>
public sealed class LyraTableExportDownloader : IAsyncDisposable
{
    private readonly LyraFileDownloader _files;
    private readonly LyraTableExporter _exporter;

    /// <summary>Creates the downloader; <c>AddLyraEuropaBlazor</c> registers one per scope.</summary>
    /// <param name="javaScript">The runtime that triggers the download.</param>
    /// <param name="exporter">The writer of the formats.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public LyraTableExportDownloader(IJSRuntime javaScript, LyraTableExporter exporter)
    {
        ArgumentNullException.ThrowIfNull(javaScript);
        ArgumentNullException.ThrowIfNull(exporter);
        _files = new LyraFileDownloader(javaScript);
        _exporter = exporter;
    }

    /// <summary>
    /// Writes <paramref name="document"/> in <paramref name="format"/> (see <see cref="LyraTableExporter.RenderAsync"/>)
    /// and downloads it as <paramref name="fileName"/> followed by the format's extension.
    /// </summary>
    /// <param name="document">The table to write.</param>
    /// <param name="format">The file format: Markdown, CSV and Excel are written by the package.</param>
    /// <param name="fileName">The file name without extension, for example <c>compte-de-resultat-2026</c>.</param>
    /// <param name="cancellationToken">Cancels the writing and the hand-over.</param>
    /// <returns>The file handed to the browser.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="document"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="fileName"/> is empty.</exception>
    /// <exception cref="NotSupportedException">Nobody writes <paramref name="format"/>.</exception>
    public async Task<LyraTableExportFile> DownloadAsync(
        LyraTableExportDocument document, LyraTableExportFormat format, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        var file = await _exporter.RenderAsync(document, format, cancellationToken);
        await _files.DownloadAsync(file.Content.ToArray(), $"{fileName.Trim()}.{file.Extension}", file.ContentType, cancellationToken);
        return file;
    }

    /// <summary>Releases the download script module.</summary>
    /// <returns>A task that completes when the module is released.</returns>
    public ValueTask DisposeAsync() => _files.DisposeAsync();
}
