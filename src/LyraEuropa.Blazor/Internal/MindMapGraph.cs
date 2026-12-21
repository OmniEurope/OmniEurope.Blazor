using System.Text.Json;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The parts of a stored mind map graph as <see cref="MindMapJson"/> reads and writes them; the
/// public document builds itself from them and hands them back to be written.
/// </summary>
internal sealed class MindMapGraph(
    string? rootId,
    IReadOnlyList<LyraMindMapNode> nodes,
    IReadOnlyList<LyraMindMapEdge> edges,
    IReadOnlyList<LyraMindMapNote> notes,
    IReadOnlyDictionary<string, JsonElement> additionalProperties)
{
    public string? RootId { get; } = rootId;
    public IReadOnlyList<LyraMindMapNode> Nodes { get; } = nodes;
    public IReadOnlyList<LyraMindMapEdge> Edges { get; } = edges;
    public IReadOnlyList<LyraMindMapNote> Notes { get; } = notes;
    public IReadOnlyDictionary<string, JsonElement> AdditionalProperties { get; } = additionalProperties;
}
