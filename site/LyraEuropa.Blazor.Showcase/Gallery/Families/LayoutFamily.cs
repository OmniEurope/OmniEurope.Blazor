using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Layout family of the gallery: its pages, in menu order.</summary>
internal static class LayoutFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyLayout", LyraIconName.Rows, typeof(LayoutStrings),
    [
        new("stacks", "StacksTitle", "StacksDescription", LyraIconName.Rows,
            ["LyraStack", "LyraDivider"],
            [
                "Layout/StacksExample.razor", "Layout/StacksExample.razor.cs",
                "Layout/StackItem.cs",
                "Layout/LayoutBlock.razor", "Layout/LayoutBlock.razor.cs",
                "Layout/StackGapsExample.razor", "Layout/StackGapsExample.razor.cs",
                "Layout/StackAlignmentsExample.razor", "Layout/StackAlignmentsExample.razor.cs",
                "Layout/StackJustificationsExample.razor", "Layout/StackJustificationsExample.razor.cs",
                "Layout/StackOrientationsExample.razor", "Layout/StackOrientationsExample.razor.cs",
                "Layout/StackOverflowExample.razor", "Layout/StackOverflowExample.razor.cs",
                "Layout/StackDividersExample.razor", "Layout/StackDividersExample.razor.cs"
            ]),
        new("rows-columns", "RowsColumnsTitle", "RowsColumnsDescription", LyraIconName.Layers,
            ["LyraRow", "LyraColumn"],
            [
                "Layout/RowsColumnsExample.razor", "Layout/RowsColumnsExample.razor.cs",
                "Layout/LayoutBlock.razor", "Layout/LayoutBlock.razor.cs",
                "Layout/RowSplitsExample.razor", "Layout/RowSplitsExample.razor.cs",
                "Layout/RowGapsExample.razor", "Layout/RowGapsExample.razor.cs",
                "Layout/RowJustificationsExample.razor", "Layout/RowJustificationsExample.razor.cs",
                "Layout/RowAlignmentsExample.razor", "Layout/RowAlignmentsExample.razor.cs",
                "Layout/RowWrapExample.razor", "Layout/RowWrapExample.razor.cs",
                "Layout/RowResponsiveExample.razor", "Layout/RowResponsiveExample.razor.cs"
            ]),
        new("cards", "CardsTitle", "CardsDescription", LyraIconName.Cards,
            ["LyraCard", "LyraProfileMenu", "LyraMenuItem", "LyraTabs", "LyraPanelMenu", "LyraLink", "LyraTooltip"],
            [
                "Layout/CardsExample.razor", "Layout/CardsExample.razor.cs",
                "Layout/CardKinds.cs", "Layout/CardSample.cs",
                "Layout/CardsHeader.razor", "Layout/CardsHeader.razor.cs",
                "Layout/CardsBody.razor", "Layout/CardsBody.razor.cs",
                "Layout/CardsFooter.razor", "Layout/CardsFooter.razor.cs",
                "Layout/CardsGalleryExample.razor", "Layout/CardsGalleryExample.razor.cs",
                "Layout/DiscCardsExample.razor", "Layout/DiscCardsExample.razor.cs",
                "Layout/SurfacesExample.razor", "Layout/SurfacesExample.razor.cs",
                "Layout/CardDensitiesExample.razor", "Layout/CardDensitiesExample.razor.cs",
                "Layout/OwnDensityExample.razor", "Layout/OwnDensityExample.razor.cs"
            ]),
        new("accordion", "AccordionTitle", "AccordionDescription", LyraIconName.ChevronDown,
            ["LyraAccordion", "LyraAccordionItem"],
            [
                "Layout/AccordionExample.razor", "Layout/AccordionExample.razor.cs",
                "Layout/AccordionAdvancedExample.razor", "Layout/AccordionAdvancedExample.razor.cs"
            ]),
        new("fieldsets", "FieldsetsTitle", "FieldsetsDescription", LyraIconName.Package,
            ["LyraFieldset"],
            [
                "Layout/FieldsetsExample.razor", "Layout/FieldsetsExample.razor.cs",
                "Layout/FieldsetsGalleryExample.razor", "Layout/FieldsetsGalleryExample.razor.cs",
                "Layout/FieldsetBoundExample.razor", "Layout/FieldsetBoundExample.razor.cs"
            ]),
        new("settings-sections", "SettingsSectionsTitle", "SettingsSectionsDescription", LyraIconName.Settings,
            ["LyraSettingsSection", "LyraSettingsTile"],
            [
                "Layout/SettingsSectionsExample.razor", "Layout/SettingsSectionsExample.razor.cs",
                "Layout/SettingsTileContent.cs",
                "Layout/SettingsSampleTile.razor", "Layout/SettingsSampleTile.razor.cs",
                "Layout/SettingsSectionsGalleryExample.razor", "Layout/SettingsSectionsGalleryExample.razor.cs"
            ]),
        new("page-shell", "PageShellTitle", "PageShellDescription", LyraIconName.Layout,
            ["LyraLayout", "LyraHeader", "LyraBody", "LyraMain", "LyraSkipLink", "LyraBootSplash", "LyraThemeScope",
             "LyraSidebar", "LyraSidebarToggle", "LyraPanelMenu", "LyraTabs", "LyraAppMenu", "LyraWindowControls"],
            [
                "Layout/PageShellExample.razor", "Layout/PageShellExample.razor.cs",
                "Layout/PageShellWidths.cs",
                "Layout/PageShellWidthExample.razor", "Layout/PageShellWidthExample.razor.cs",
                "Layout/SidebarShellExample.razor", "Layout/SidebarShellExample.razor.cs",
                "Layout/EndSidebarShellExample.razor", "Layout/EndSidebarShellExample.razor.cs",
                "Layout/OverlayRailShellExample.razor", "Layout/OverlayRailShellExample.razor.cs",
                "Layout/ScrollingTabsExample.razor", "Layout/ScrollingTabsExample.razor.cs",
                "Layout/ApplicationShellExample.razor", "Layout/ApplicationShellExample.razor.cs"
            ]),
        new("details", "DetailsTitle", "DetailsDescription", LyraIconName.Document,
            ["LyraDetailShell", "LyraPageHeader", "LyraDescriptionList", "LyraDescriptionItem", "LyraRelativeTime", "LyraEmptyState"],
            [
                "Layout/DetailsExample.razor", "Layout/DetailsExample.razor.cs",
                "Layout/PinnedActionsExample.razor",
                "Layout/EmptyStatesExample.razor"
            ]),
        new("stat-tiles", "StatTilesTitle", "StatTilesDescription", LyraIconName.ChartBar,
            ["LyraStatTile", "LyraFactTile", "LyraFactTileRow", "LyraTileGrid"],
            [
                "Layout/StatTilesExample.razor", "Layout/StatTilesExample.razor.cs",
                "Layout/StatTilesGalleryExample.razor", "Layout/StatTilesGalleryExample.razor.cs",
                "Layout/StatTilesColumnsExample.razor", "Layout/StatTilesColumnsExample.razor.cs",
                "Layout/StatTilesWrapExample.razor",
                "Layout/StatTilesFitExample.razor",
                "Layout/StatTilesSizesExample.razor",
                "Layout/FactTilesExample.razor",
                "Layout/FactTilesNarrowExample.razor",
                "Layout/TileGridExample.razor", "Layout/TileGridExample.razor.cs",
                "Layout/TileGridNaturalExample.razor",
                "Layout/TileGridUniformExample.razor", "Layout/TileGridUniformExample.razor.cs"
            ]),
        new("nav-tiles", "NavTilesTitle", "NavTilesDescription", LyraIconName.SquaresFour,
            ["LyraNavTile", "LyraTileGrid"],
            [
                "Layout/NavTilesExample.razor", "Layout/NavTilesExample.razor.cs",
                "Layout/NavTilesTonesExample.razor", "Layout/NavTilesTonesExample.razor.cs",
                "Layout/NavTilesAutoHueExample.razor",
                "Layout/NavTilesFavoriteExample.razor", "Layout/NavTilesFavoriteExample.razor.cs",
                "Layout/NavTilesTintedExample.razor", "Layout/NavTilesTintedExample.razor.cs",
                "Layout/NavTilesFitTitleExample.razor", "Layout/NavTilesFitTitleExample.razor.cs",
                "Layout/NavTilesFitGridExample.razor",
                "Layout/TileGridFluidExample.razor", "Layout/TileGridFluidExample.razor.cs"
            ])
    ]);
}
