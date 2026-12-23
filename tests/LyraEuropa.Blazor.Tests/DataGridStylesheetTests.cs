namespace LyraEuropa.Blazor.Tests;

/// <summary>What the stylesheet gives the grid's fixed rows and small header controls, read from the shipped CSS.</summary>
public sealed class DataGridStylesheetTests
{
    [Fact]
    public void FixedRowHeight_WithoutAnEstimate_IsDrawnAtTheDensityToken()
    {
        // The rows read --lyra-row-height; the grid defaults it to the token the virtualization reads
        // as its item size (the script writes the consumer's height nearer to the rows, on the viewport).
        var grid = ShippedLookTests.Body(".lyra-data-grid--fixed-row-height");

        Assert.Equal("var(--lyra-grid-row-estimate)", ShippedLookTests.Value(grid, "--lyra-row-height"));
    }

    [Theory]
    [InlineData(".lyra-data-grid__icon-button")]
    [InlineData(".lyra-data-grid__filter-menu-toggle")]
    public void HeaderControls_AreAtLeast24PixelsWide_AndTall_WhateverTheDensity(string selector)
    {
        // WCAG 2.2 AA 2.5.8: the padding of the density alone made a compact one 20 px high.
        var body = ShippedLookTests.Body(selector);

        Assert.Equal("1.5rem", ShippedLookTests.Value(body, "min-block-size"));
        Assert.Equal("1.5rem", ShippedLookTests.Value(body, "min-inline-size"));
    }

    [Fact]
    public void FilterMenuToggle_CountsItsPaddingInsideTheMinimum()
    {
        // A summary is content-box: without it the 24 px floor came out as 32 px once the padding was added.
        Assert.Equal("border-box", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid__filter-menu-toggle"), "box-sizing"));
    }

    [Fact]
    public void RowActions_KeepTheSquareOfTheStatusBadges()
    {
        Assert.Equal("0", ShippedLookTests.Value(ShippedLookTests.Body(".lyra-data-grid__row > td .lyra-data-grid__icon-button"), "min-block-size"));
    }

    [Fact]
    public void TheOptionsOfACheckableFilter_FollowTheDensity_LikeThoseOfAMultiSelect()
    {
        // A fixed padding kept them at one height in the three densities, which only the showcase density probe saw.
        var filter = ShippedLookTests.Value(ShippedLookTests.Body(".lyra-multi-select__label"), "padding");

        Assert.Contains("var(--lyra-item-pad-y)", filter, StringComparison.Ordinal);
        Assert.Equal(ShippedLookTests.Value(ShippedLookTests.Body(".lyra-multi-select-compact__empty"), "padding"), filter);
    }
}
