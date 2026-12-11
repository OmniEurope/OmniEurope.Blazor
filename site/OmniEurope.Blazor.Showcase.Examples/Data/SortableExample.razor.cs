using Microsoft.AspNetCore.Components;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Showcase.Examples.Data;

/// <summary>Nine pictures put in order by mouse, finger, pen or keyboard, several at once, or dropped on an album or the archive.</summary>
public partial class SortableExample
{
    private static readonly Picture[] All =
    [
        new(1, "Sunrise", OmniIconName.CloudSun),
        new(2, "Lake", OmniIconName.Drop),
        new(3, "Forest", OmniIconName.Leaf),
        new(4, "Snow", OmniIconName.Snowflake),
        new(5, "Storm", OmniIconName.CloudLightning),
        new(6, "Night", OmniIconName.MoonStars),
        new(7, "Rain", OmniIconName.CloudRain),
        new(8, "Wind", OmniIconName.Wind),
        new(9, "Fog", OmniIconName.CloudFog)
    ];

    /// <summary>Tiles in a grid (the default here), or one under the other.</summary>
    [Parameter]
    public bool Grid { get; set; } = true;

    private OmniSortableLayout Layout => Grid ? OmniSortableLayout.Grid : OmniSortableLayout.List;

    private IReadOnlyList<Picture> Pictures { get; set; } = All;

    private IReadOnlyList<Picture> Selected { get; set; } = [];

    private List<Picture> Album { get; } = [];

    private List<Picture> Archive { get; } = [];

    private static object KeyOf(Picture picture) => picture.Id;

    private static string LabelOf(Picture picture) => picture.Name;

    private void Move(OmniSortableMove<Picture> move) => Pictures = move.ApplyTo(Pictures);

    private void Drop(OmniSortableDrop<Picture> drop)
    {
        (drop.Zone == "album" ? Album : Archive).AddRange(drop.Items);
        Pictures = [.. Pictures.Except(drop.Items)];
        Selected = [];
    }

    private void Reset()
    {
        Pictures = All;
        Selected = [];
        Album.Clear();
        Archive.Clear();
    }

    /// <summary>A picture of the example: its identity, its name and the icon that stands for it.</summary>
    private sealed record Picture(int Id, string Name, OmniIconName Icon);
}
