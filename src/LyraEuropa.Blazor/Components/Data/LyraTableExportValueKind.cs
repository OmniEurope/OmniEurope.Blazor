namespace LyraEuropa.Blazor.Components;

/// <summary>What the cells of an exported column hold, so a spreadsheet gets numbers and dates, not their text.</summary>
public enum LyraTableExportValueKind
{
    /// <summary>Text: only <see cref="LyraTableExportCell.Text"/> is set.</summary>
    Text,

    /// <summary>A number: <see cref="LyraTableExportCell.Number"/> is set on the cells that hold one.</summary>
    Number,

    /// <summary>A date, with or without a time: <see cref="LyraTableExportCell.Date"/> is set on the cells that hold one.</summary>
    Date,

    /// <summary>True or false: <see cref="LyraTableExportCell.Boolean"/> is set on the cells that hold one.</summary>
    Boolean
}
