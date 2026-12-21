namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A file format a table is exported to (see <see cref="LyraTableExporter"/>; a grid chooses its formats with
/// <see cref="LyraDataGrid{TItem}.ExportMarkdown"/>, <see cref="LyraDataGrid{TItem}.ExportCsv"/>,
/// <see cref="LyraDataGrid{TItem}.ExportExcel"/> and <see cref="LyraDataGrid{TItem}.ExportPdf"/>). The package
/// writes <see cref="Markdown"/>, <see cref="Csv"/> and <see cref="Excel"/> itself; <see cref="Pdf"/> is written by the host,
/// through an <see cref="ILyraTableExportRenderer"/>.
/// </summary>
public enum LyraTableExportFormat
{
    /// <summary>A Markdown document: what the rows answer to, then the table. Written by the package.</summary>
    Markdown,

    /// <summary>Comma-separated values (RFC 4180), the table alone. Written by the package.</summary>
    Csv,

    /// <summary>A spreadsheet workbook (<c>.xlsx</c>), typed cells under a bold heading row. Written by the package.</summary>
    Excel,

    /// <summary>A PDF document. Written by the host's renderer.</summary>
    Pdf
}
