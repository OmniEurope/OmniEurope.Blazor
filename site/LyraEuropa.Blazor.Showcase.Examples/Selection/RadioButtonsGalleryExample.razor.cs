using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Selection;

/// <summary>Radio lists bound to an integer, an enumeration and a string, the last one disabled.</summary>
public partial class RadioButtonsGalleryExample
{
    private static readonly IReadOnlyList<LyraOption<string>> ShippingOptions =
    [
        new("standard", "Standard"),
        new("express", "Express"),
        new("pickup", "Agency pickup")
    ];

    private static readonly IReadOnlyList<LyraOption<int>> PassengerOptions =
    [
        new(1, "1"),
        new(2, "2"),
        new(3, "3"),
        new(4, "4")
    ];

    private static readonly IReadOnlyList<LyraOption<LyraSeverity>> SeverityOptions =
    [
        new(LyraSeverity.Info, "Information"),
        new(LyraSeverity.Success, "Success"),
        new(LyraSeverity.Warning, "Warning"),
        new(LyraSeverity.Danger, "Danger")
    ];

    private int Passengers { get; set; } = 2;

    private LyraSeverity Severity { get; set; } = LyraSeverity.Warning;

    private string FrozenShipping { get; set; } = "express";
}
