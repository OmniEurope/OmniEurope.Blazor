using System.Text.Json;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The parts of a stored mind map graph as <see cref="MindMapJson"/> reads and writes them; the
/// public document builds itself from them and hands them back to be written.
/// </summary>
internal sealed record MindMapGraph(
    string? RootId,
    IReadOnlyList<LyraMindMapNode> Nodes,
    IReadOnlyList<LyraMindMapEdge> Edges,
    IReadOnlyList<LyraMindMapNote> Notes,
    IReadOnlyDictionary<string, JsonElement> AdditionalProperties);
