using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Data;

/// <summary>A virtualized, grouped grid that fills the height left in its frame.</summary>
public partial class DataGridFillExample
{
    private IReadOnlyList<LyraDataGridGroup> _grouping = [new(nameof(CaseRow.Country))];
}
