using System.Globalization;
using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Components.Gallery.Data;

/// <summary>The Data grid page: the settings of a flights grid, which drive its example, then a date-range filter on its own.</summary>
public partial class DataGridPage
{
    private static readonly int[] PageSizes = [5, 10, 20, 50];
    private static readonly int[] NumericPageCounts = [0, 3, 5, 7];

    [Inject]
    private IStringLocalizer<DataStrings> Text { get; set; } = default!;

    // ---- data ---------------------------------------------------------------------------------

    private bool Virtualize { get; set; } = true;

    private bool EmptyData { get; set; }

    private bool IsLoading { get; set; }

    private bool ShowLoadingBar { get; set; } = true;

    private LyraLoadingBarMode LoadingBarMode { get; set; } = LyraLoadingBarMode.Sweep;

    // ---- paging -------------------------------------------------------------------------------

    private bool AllowPaging { get; set; } = true;

    private int PageSize { get; set; } = 10;

    private LyraDataGridPlacement PagerPlacement { get; set; } = LyraDataGridPlacement.Bottom;

    private LyraJustification PagerJustify { get; set; } = LyraJustification.Between;

    private int NumericPageCount { get; set; } = 5;

    private bool ShowPageSizeOptions { get; set; } = true;

    private bool ShowPagingSummary { get; set; } = true;

    private bool AlwaysShowPager { get; set; } = true;

    // ---- sorting and filters ------------------------------------------------------------------

    private bool AllowSorting { get; set; } = true;

    private bool AllowFiltering { get; set; } = true;

    private LyraDataGridFilterMode FilterMode { get; set; } = LyraDataGridFilterMode.Simple;

    private bool HeaderFilterMenu { get; set; }

    private bool HideFilterMenuOnSelect { get; set; } = true;

    private bool CaseSensitiveFilters { get; set; }

    private bool IgnoreDiacritics { get; set; } = true;

    // ---- rows ---------------------------------------------------------------------------------

    private LyraDataGridSelectionMode SelectionMode { get; set; } = LyraDataGridSelectionMode.Multiple;

    private bool SelectOnRowClick { get; set; }

    private bool LockCancelled { get; set; } = true;

    private bool ShowEditColumn { get; set; } = true;

    private LyraDataGridRowMode EditMode { get; set; } = LyraDataGridRowMode.Single;

    private bool ShowDetails { get; set; } = true;

    private LyraDataGridRowMode ExpandMode { get; set; } = LyraDataGridRowMode.Multiple;

    private bool ShowExpandAll { get; set; } = true;

    private bool AllowGrouping { get; set; } = true;

    private bool ShowGroupPanel { get; set; } = true;

    private bool AllGroupsExpanded { get; set; } = true;

    private bool ShowExpandAllGroups { get; set; } = true;

    // ---- columns and look ---------------------------------------------------------------------

    private bool AllowColumnResize { get; set; } = true;

    private bool AllowColumnReorder { get; set; } = true;

    private bool AllowColumnHide { get; set; } = true;

    private bool ShowResetLayout { get; set; }

    private bool AllowColumnFreeze { get; set; } = true;

    private bool ShowExportButtonText { get; set; } = true;

    private bool FreezeNumber { get; set; } = true;

    private LyraDataGridHeaderWrap HeaderWrap { get; set; } = LyraDataGridHeaderWrap.Wrap;

    private bool HighlightActiveColumn { get; set; } = true;

    private LyraDensity Density { get; set; } = LyraDensity.Compact;

    private LyraDataGridLines GridLines { get; set; } = LyraDataGridLines.Horizontal;

    private bool AlternatingRows { get; set; } = true;

    private bool HighlightRowOnHover { get; set; } = true;

    private bool FixedRowHeight { get; set; }

    private LyraDataGridPlacement FooterPlacement { get; set; } = LyraDataGridPlacement.Bottom;

    private bool Responsive { get; set; }

    // ---- derived state ------------------------------------------------------------------------

    private bool PagingDisabled => Virtualize || !AllowPaging;

    private bool DetailsDisabled => Virtualize || !ShowDetails;

    private bool GroupingDisabled => Virtualize || !AllowGrouping;

    // ---- options of the settings --------------------------------------------------------------

    private IReadOnlyList<LyraOption<LyraLoadingBarMode>> LoadingBarModeOptions =>
    [
        new(LyraLoadingBarMode.Sweep, Text["DataGridLoadingBarSweep"]),
        new(LyraLoadingBarMode.Continuous, Text["DataGridLoadingBarContinuous"])
    ];

    private IReadOnlyList<LyraOption<int>> PageSizeChoices => PagerChoices.PageSizes(PageSizes);

    private IReadOnlyList<LyraOption<int>> NumericPageChoices =>
        PagerChoices.NumericPages(NumericPageCounts, Text["DataGridNumericPagesNone"]);

    private IReadOnlyList<LyraOption<LyraDataGridPlacement>> PagerPositionOptions =>
    [
        new(LyraDataGridPlacement.Bottom, Text["DataGridPagerBottom"]),
        new(LyraDataGridPlacement.Top, Text["DataGridPagerTop"]),
        new(LyraDataGridPlacement.TopAndBottom, Text["DataGridPagerBoth"])
    ];

    private IReadOnlyList<LyraOption<LyraJustification>> PagerAlignOptions =>
    [
        new(LyraJustification.Start, Text["DataGridAlignStart"]),
        new(LyraJustification.Center, Text["DataGridAlignCenter"]),
        new(LyraJustification.End, Text["DataGridAlignEnd"]),
        new(LyraJustification.Between, Text["DataGridAlignBetween"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridFilterMode>> FilterModeOptions =>
    [
        new(LyraDataGridFilterMode.Simple, Text["DataGridFilterSimple"]),
        new(LyraDataGridFilterMode.SimpleWithMenu, Text["DataGridFilterSimpleWithMenu"]),
        new(LyraDataGridFilterMode.Advanced, Text["DataGridFilterAdvanced"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridSelectionMode>> SelectionModeOptions =>
    [
        new(LyraDataGridSelectionMode.None, Text["DataGridSelectionNone"]),
        new(LyraDataGridSelectionMode.Single, Text["DataGridSelectionSingle"]),
        new(LyraDataGridSelectionMode.Multiple, Text["DataGridSelectionMultiple"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridRowMode>> EditModeOptions =>
    [
        new(LyraDataGridRowMode.Single, Text["DataGridEditSingle"]),
        new(LyraDataGridRowMode.Multiple, Text["DataGridEditMultiple"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridRowMode>> ExpandModeOptions =>
    [
        new(LyraDataGridRowMode.Single, Text["DataGridExpandSingle"]),
        new(LyraDataGridRowMode.Multiple, Text["DataGridExpandMultiple"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridHeaderWrap>> HeaderWrapOptions =>
    [
        new(LyraDataGridHeaderWrap.Wrap, Text["DataGridHeaderWrapWrap"]),
        new(LyraDataGridHeaderWrap.Truncate, Text["DataGridHeaderWrapTruncate"])
    ];

    private IReadOnlyList<LyraOption<LyraDensity>> DensityOptions =>
    [
        new(LyraDensity.Compact, Text["DataGridDensityCompact"]),
        new(LyraDensity.Comfortable, Text["DataGridDensityComfortable"]),
        new(LyraDensity.Spacious, Text["DataGridDensitySpacious"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridLines>> GridLinesOptions =>
    [
        new(LyraDataGridLines.None, Text["DataGridLinesNone"]),
        new(LyraDataGridLines.Horizontal, Text["DataGridLinesHorizontal"]),
        new(LyraDataGridLines.Vertical, Text["DataGridLinesVertical"]),
        new(LyraDataGridLines.Both, Text["DataGridLinesBoth"])
    ];

    private IReadOnlyList<LyraOption<LyraDataGridPlacement>> FooterPositionOptions =>
    [
        new(LyraDataGridPlacement.Bottom, Text["DataGridFooterBottom"]),
        new(LyraDataGridPlacement.Top, Text["DataGridFooterTop"])
    ];
}
