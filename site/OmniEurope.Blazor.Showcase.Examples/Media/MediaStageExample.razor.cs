using Microsoft.AspNetCore.Components;
using OmniEurope.Blazor.Components;

namespace OmniEurope.Blazor.Showcase.Examples.Media;

/// <summary>A media stage of up to seven participants, drawn as coloured placeholders, with the main one bound.</summary>
public partial class MediaStageExample
{
    private static readonly Participant[] Everyone =
    [
        new(1, "Ada", 1),
        new(2, "Grace", 2),
        new(3, "Linus", 3),
        new(4, "Margaret", 4),
        new(5, "Alan", 5),
        new(6, "Katherine", 6),
        new(7, "Dennis", 7)
    ];

    /// <summary>How many participants the stage shows, from 0 to 7: one main item and up to six thumbnails.</summary>
    [Parameter]
    public int Count { get; set; } = 7;

    /// <summary>How the stage places the participants: one large and thumbnails, or all at the same size.</summary>
    [Parameter]
    public OmniMediaStageLayout Layout { get; set; } = OmniMediaStageLayout.Spotlight;

    /// <summary>The columns of the grid layout, from 1 to 6; null chooses from the number of participants.</summary>
    [Parameter]
    public int? Columns { get; set; }

    private Participant? Main { get; set; }

    private IReadOnlyList<Participant> Shown => Everyone.Take(Math.Clamp(Count, 0, Everyone.Length)).ToArray();

    /// <summary>
    /// The participant the stage really puts on the big screen: the bound one while it is among those shown (same key),
    /// the first shown otherwise, as the stage recentres on its own.
    /// </summary>
    private Participant? OnStage
    {
        get
        {
            var shown = Shown;
            return shown.FirstOrDefault(participant => Main is not null && participant.Id == Main.Id) ?? shown.FirstOrDefault();
        }
    }

    private void ResetMain() => Main = null;

    private sealed record Participant(int Id, string Name, int Tone);
}
