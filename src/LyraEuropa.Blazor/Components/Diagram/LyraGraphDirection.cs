namespace LyraEuropa.Blazor.Components;

/// <summary>Which way the layers of <see cref="LyraGraphLayout.Layered(IReadOnlyList{LyraGraphLayoutNode}, IReadOnlyList{LyraGraphLayoutEdge}, LyraGraphLayoutOptions?)"/> follow each other.</summary>
public enum LyraGraphDirection
{
    /// <summary>Layers are columns: an edge goes from left to right.</summary>
    LeftToRight,

    /// <summary>Layers are rows: an edge goes from top to bottom.</summary>
    TopToBottom
}
