using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Selection;

/// <summary>Drop-downs bound to an enumeration, an integer and a string, with an empty entry and disabled.</summary>
public partial class DropDownGalleryExample
{
    private static readonly IReadOnlyList<LyraOption<string>> CityOptions =
    [
        new("bru", "Brussels"),
        new("gand", "Ghent"),
        new("liege", "Liège"),
        new("namur", "Namur")
    ];

    private static readonly IReadOnlyList<LyraOption<LyraControlSize>> SizeOptions =
    [
        new(LyraControlSize.Small, "Small"),
        new(LyraControlSize.Medium, "Medium"),
        new(LyraControlSize.Large, "Large")
    ];

    private static readonly IReadOnlyList<LyraOption<int>> SeatOptions =
    [
        new(2, "2 seats"),
        new(4, "4 seats"),
        new(6, "6 seats"),
        new(8, "8 seats")
    ];

    private LyraControlSize Size { get; set; } = LyraControlSize.Medium;

    private int Seats { get; set; } = 4;

    private string? City { get; set; }

    private string FrozenCity { get; set; } = "liege";
}
