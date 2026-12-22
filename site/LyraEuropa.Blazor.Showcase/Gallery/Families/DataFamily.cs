using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Data family of the gallery: its pages, in menu order.</summary>
internal static class DataFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyData", LyraIconName.Database, typeof(DataStrings),
    [
        new("data-grid", "DataGridTitle", "DataGridDescription", LyraIconName.Table,
            ["LyraDataGrid", "LyraDataGridColumn", "LyraDataGridFilterCombo", "LyraDataGridFilterMultiSelect", "LyraDataGridFilterDateRange", "LyraMarkdownExportButton"],
            [
                "Data/DataGridExample.razor", "Data/DataGridExample.razor.cs",
                "Data/DataGridFlightColumns.razor", "Data/DataGridFlightColumns.razor.cs",
                "Data/DataGridFlightDetail.razor", "Data/DataGridFlightDetail.razor.cs",
                "Data/DataGridDateRangeExample.razor", "Data/DataGridDateRangeExample.razor.cs",
                "Data/Flight.cs"
            ]),
        new("data-grid-variants", "DataGridVariantsTitle", "DataGridVariantsDescription", LyraIconName.Rows,
            ["LyraDataGrid", "LyraDataGridFilterDate", "LyraDataGridFilterDateRange", "LyraImage", "LyraLink", "LyraTableExportDownloader", "LyraFilterHighlight", "LyraFileDownloader"],
            [
                "Data/DataGridCasesExample.razor",
                "Data/DataGridDateFilterEditorExample.razor",
                "Data/DataGridContentSizingExample.razor", "Data/DataGridContentSizingExample.razor.cs",
                "Data/DataGridTemplatedSizingExample.razor", "Data/DataGridTemplatedSizingExample.razor.cs",
                "Data/DataGridTruncationExample.razor",
                "Data/DataGridCappedExample.razor",
                "Data/DataGridRunStatusExample.razor", "Data/DataGridRunStatusExample.razor.cs",
                "Data/DataGridTreeExample.razor", "Data/DataGridTreeExample.razor.cs",
                "Data/DataGridTreeVirtualExample.razor", "Data/DataGridTreeVirtualExample.razor.cs",
                "Data/DataGridEditExample.razor", "Data/DataGridEditExample.razor.cs",
                "Data/DataGridPicturesExample.razor", "Data/DataGridPicturesExample.razor.cs",
                "Data/DataGridFillExample.razor", "Data/DataGridFillExample.razor.cs",
                "Data/DataGridFillBoxExample.razor", "Data/DataGridFillBoxExample.razor.cs",
                "Data/FilterHighlightExample.razor", "Data/FilterHighlightExample.razor.cs",
                "Data/FileDownloadExample.razor", "Data/FileDownloadExample.razor.cs",
                "Data/CaseRow.cs", "Data/SiteRow.cs", "Data/StatementLine.cs", "Data/ArchiveNode.cs", "Data/PipelineRun.cs",
                "Data/DataGridLineOptions.cs"
            ]),
        new("data-grid-runs", "DataGridRunsTitle", "DataGridRunsDescription", LyraIconName.Gauge,
            ["LyraDataGrid", "LyraDataGridColumn"],
            [
                "Data/DataGridRunsExample.razor", "Data/DataGridRunsExample.razor.cs",
                "Data/PipelineRun.cs"
            ]),
        new("data-grid-advanced", "DataGridAdvancedTitle", "DataGridAdvancedDescription", LyraIconName.Sliders,
            ["LyraDataGrid", "LyraDataGridFilterCombo", "LyraDataGridFilterMultiSelect"],
            [
                "Data/DataGridAdvancedExample.razor", "Data/DataGridAdvancedExample.razor.cs",
                "Data/CaseRow.cs",
                "Data/DataGridLineOptions.cs"
            ]),
        new("data-list", "DataListTitle", "DataListDescription", LyraIconName.ListBullets,
            ["LyraDataList", "LyraPager", "LyraAnsiText", "LyraMarkdownExportButton"],
            [
                "Data/DataListExample.razor", "Data/DataListExample.razor.cs",
                "Data/DataListGalleryExample.razor", "Data/DataListGalleryExample.razor.cs",
                "Data/DataListCardsExample.razor", "Data/DataListCardsExample.razor.cs",
                "Data/DataListDensityExample.razor", "Data/DataListDensityExample.razor.cs",
                "Data/DataListVirtualExample.razor", "Data/DataListVirtualExample.razor.cs",
                "Data/DataListAnsiExample.razor", "Data/DataListAnsiExample.razor.cs",
                "Data/Product.cs"
            ]),
        new("tree", "TreeTitle", "TreeDescription", LyraIconName.Graph,
            ["LyraTree", "LyraTreeItem", "LyraDataGrid"],
            [
                "Data/TreeStaticExample.razor", "Data/TreeStaticExample.razor.cs",
                "Data/TreeDataExample.razor", "Data/TreeDataExample.razor.cs",
                "Data/TreeCustomContentExample.razor", "Data/TreeCustomContentExample.razor.cs",
                "Data/TreeMoveExample.razor", "Data/TreeMoveExample.razor.cs",
                "Data/TreeAccountsExample.razor", "Data/TreeAccountsExample.razor.cs"
            ]),
        new("spreadsheet", "SpreadsheetTitle", "SpreadsheetDescription", LyraIconName.Calculator,
            ["LyraSpreadsheet"],
            [
                "Data/SpreadsheetExample.razor", "Data/SpreadsheetExample.razor.cs"
            ]),
        new("collections", "CollectionsTitle", "CollectionsDescription", LyraIconName.Columns,
            ["LyraSortableList", "LyraDropZone", "LyraKanban", "LyraLogViewer"],
            [
                "Data/SortableExample.razor", "Data/SortableExample.razor.cs",
                "Data/KanbanExample.razor", "Data/KanbanExample.razor.cs",
                "Data/LogViewerExample.razor", "Data/LogViewerExample.razor.cs"
            ]),
        new("system-journal", "SystemJournalTitle", "SystemJournalDescription", LyraIconName.Document,
            ["LyraSystemJournalPage", "LyraJournalRules", "LyraJournalEntryView"],
            [
                "Data/SystemJournalExample.razor", "Data/SystemJournalExample.razor.cs",
                "Data/JournalPartsExample.razor", "Data/JournalPartsExample.razor.cs",
                "Data/DemonstrationJournal.cs", "Data/DemonstrationJournalFilter.cs"
            ])
    ]);
}
