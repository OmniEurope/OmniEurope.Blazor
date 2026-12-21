using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>A proofreader whose corrections and "ignore all" fail, as an unreachable service's do.</summary>
internal abstract class UnreachableProofreader : LyraHtmlEditorProofreader
{
    public override bool CanIgnoreAll => true;

    public override Task<IReadOnlyList<string>> SuggestAsync(
        LyraHtmlEditorProofreadingText text, LyraHtmlEditorProofreadingIssue issue, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("dictionnaire absent");

    public override Task IgnoreAllAsync(string passage, string? language) => throw new IOException("lecture seule");
}
