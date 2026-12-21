using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Selection;

/// <summary>The field, one-file zone and reduced several-file zone forms of the upload component.</summary>
public partial class UploadFormExample
{
    private IReadOnlyList<LyraUploadFile> Manifest { get; set; } = [];

    private IReadOnlyList<LyraUploadFile> Archive { get; set; } = [];

    /// <summary>Four attachments already there, one more than the reduced list shows.</summary>
    private IReadOnlyList<LyraUploadFile> Attachments { get; set; } = UploadSamples.Attachments();
}
