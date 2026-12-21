using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Foundations;

/// <summary>The three fits, each on a portrait image in a landscape box and a landscape image in a portrait box.</summary>
public partial class ImageFitsExample
{
    private static readonly LyraImageFit[] Fits = Enum.GetValues<LyraImageFit>();

    private static string HintOf(LyraImageFit fit) => fit switch
    {
        LyraImageFit.Contain => "The whole image, with empty bands.",
        LyraImageFit.Cover => "The box filled, the image cropped.",
        _ => "No fitting: in an imposed box, the image is stretched."
    };
}
