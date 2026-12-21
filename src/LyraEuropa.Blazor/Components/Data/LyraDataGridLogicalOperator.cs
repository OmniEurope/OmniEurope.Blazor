namespace LyraEuropa.Blazor.Components;

/// <summary>How the two conditions of one column filter are combined (<see cref="LyraDataGridFilterMode.Advanced"/>).</summary>
public enum LyraDataGridLogicalOperator
{
    /// <summary>A row must match both conditions. The default.</summary>
    And,

    /// <summary>A row matches when it matches either condition.</summary>
    Or
}
