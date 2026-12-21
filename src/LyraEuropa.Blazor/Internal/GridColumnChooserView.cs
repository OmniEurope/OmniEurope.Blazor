using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The markup of the column chooser (<see cref="GridColumnChooser{TItem}"/>), at the end of the grid's header
/// bar: an <see cref="LyraPopover"/> whose icon trigger opens a list of one row per column, an
/// <see cref="LyraCheckBox{TValue}"/> named by the column (<c>AllowColumnHide</c>), its two arrow
/// <see cref="LyraButton"/>s (<c>AllowColumnReorder</c>), its freeze <see cref="LyraToggleButton"/>
/// (<c>AllowColumnFreeze</c>), then the reset of the layout (<c>ShowResetLayout</c>).
/// Written in C#, the grid's markup file being at its size budget. Rows are keyed by column, so a moved row
/// keeps its controls; the focus is then given back to its arrow.
/// </summary>
internal sealed class GridColumnChooserView<TItem>(IGridHost<TItem> grid, IGridColumnChooserModel<TItem> chooser)
{
    /// <summary>The name of a column in the chooser: its title, else its key (a column titled by a template).</summary>
    internal static string NameOf(LyraDataGridColumnDefinition<TItem> column) =>
        string.IsNullOrWhiteSpace(column.Title) ? column.Key : column.Title;

    /// <summary>The chooser, rendered by the header bar while <see cref="GridColumnChooser{TItem}.Shown"/>.</summary>
    internal RenderFragment Render => builder =>
    {
        var label = grid.Text("GridColumnChooser");
        builder.OpenComponent<LyraPopover>(0);
        builder.AddComponentParameter(1, nameof(LyraPopover.Class), "lyra-data-grid__chooser");
        builder.AddComponentParameter(2, nameof(LyraPopover.Size), grid.Classes.BarButtonSize);
        builder.AddComponentParameter(3, nameof(LyraPopover.TriggerClass), grid.Classes.ChooserToggleClass);
        builder.AddComponentParameter(4, nameof(LyraPopover.Label), label);
        builder.AddComponentParameter(5, nameof(LyraPopover.Placement), LyraPopoverPlacement.BottomEnd);
        builder.AddComponentParameter(6, nameof(LyraPopover.TriggerIcon), Icon(LyraIconName.Columns));
        builder.AddComponentParameter(7, nameof(LyraPopover.ChildContent), Panel(label));
        builder.CloseComponent();
    };

    private RenderFragment Panel(string label) => builder =>
    {
        builder.OpenElement(0, "ul");
        builder.AddAttribute(1, "class", "lyra-data-grid__chooser-list");
        builder.AddAttribute(2, "aria-label", label);
        builder.AddElementReferenceCapture(3, reference => chooser.List = reference);
        foreach (var column in chooser.Entries)
        {
            builder.OpenElement(4, "li");
            builder.SetKey(column.Key);
            builder.AddAttribute(5, "class", "lyra-data-grid__chooser-item");
            builder.AddAttribute(6, "data-lyra-chooser-col", column.Key);
            builder.AddContent(7, Row(column));
            builder.CloseElement();
        }

        builder.CloseElement();
        if (grid.ShowResetLayout)
        {
            builder.OpenComponent<LyraButton>(8);
            builder.AddComponentParameter(9, nameof(LyraButton.Variant), LyraButtonVariant.Secondary);
            builder.AddComponentParameter(10, nameof(LyraButton.Size), LyraControlSize.Small);
            builder.AddComponentParameter(11, nameof(LyraButton.Class), "lyra-data-grid__chooser-reset");
            builder.AddComponentParameter(12, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(grid, chooser.ResetAsync));
            builder.AddComponentParameter(13, nameof(LyraButton.Icon), Icon(LyraIconName.Reset));
            builder.AddComponentParameter(14, nameof(LyraButton.ChildContent), (RenderFragment)(content =>
            {
                content.OpenElement(0, "span");
                content.AddContent(1, grid.Text("GridResetLayout"));
                content.CloseElement();
            }));
            builder.CloseComponent();
        }
    };

    private RenderFragment Row(LyraDataGridColumnDefinition<TItem> column) => builder =>
    {
        var name = NameOf(column);
        if (grid.AllowColumnHide)
        {
            var shown = chooser.IsVisible(column);
            builder.OpenComponent<LyraCheckBox<bool>>(0);
            builder.AddComponentParameter(1, nameof(LyraCheckBox<bool>.Class), "lyra-data-grid__chooser-check");
            builder.AddComponentParameter(2, nameof(LyraCheckBox<bool>.Value), shown);
            builder.AddComponentParameter(3, nameof(LyraCheckBox<bool>.ValueExpression), (Expression<Func<bool>>)(() => shown));
            builder.AddComponentParameter(4, nameof(LyraCheckBox<bool>.ValueChanged), EventCallback.Factory.Create<bool>(grid, visible => chooser.ToggleAsync(column, visible)));
            builder.AddComponentParameter(5, nameof(LyraCheckBox<bool>.Disabled), !chooser.CanToggle(column));
            builder.AddComponentParameter(6, nameof(LyraCheckBox<bool>.ChildContent), (RenderFragment)(content => content.AddContent(0, name)));
            builder.CloseComponent();
        }
        else
        {
            builder.OpenElement(7, "span");
            builder.AddAttribute(8, "class", "lyra-data-grid__chooser-name");
            builder.AddContent(9, name);
            builder.CloseElement();
        }

        if (grid.AllowColumnReorder)
        {
            builder.OpenElement(10, "span");
            builder.AddAttribute(11, "class", "lyra-data-grid__chooser-moves");
            builder.AddContent(12, Arrow(column, name, -1));
            builder.AddContent(13, Arrow(column, name, 1));
            builder.CloseElement();
        }

        if (grid.AllowColumnFreeze)
        {
            builder.AddContent(14, Freeze(column, name));
        }
    };

    /// <summary>
    /// The freeze toggle of a column: its name stays "Freeze the column …" and <c>aria-pressed</c> tells whether
    /// it is frozen. It carries <c>data-lyra-move="0"</c>, the move control that moves nothing, so the focus
    /// comes back to it once the row took its new place in the list.
    /// </summary>
    private RenderFragment Freeze(LyraDataGridColumnDefinition<TItem> column, string name) => builder =>
    {
        var frozen = chooser.IsFrozen(column);
        var text = grid.Text("GridColumnFreeze", name);
        builder.OpenComponent<LyraToggleButton>(0);
        builder.AddComponentParameter(1, nameof(LyraToggleButton.Class), "lyra-data-grid__chooser-freeze");
        builder.AddComponentParameter(2, nameof(LyraToggleButton.Size), LyraControlSize.Small);
        builder.AddComponentParameter(3, nameof(LyraToggleButton.Label), text);
        builder.AddComponentParameter(4, nameof(LyraToggleButton.Value), frozen);
        builder.AddComponentParameter(5, nameof(LyraToggleButton.ValueChanged), EventCallback.Factory.Create<bool>(grid, value => chooser.FreezeAsync(column, value)));
        builder.AddComponentParameter(6, nameof(LyraToggleButton.ChildContent), Icon(LyraIconName.Pin));
        builder.AddComponentParameter(7, "title", text);
        builder.AddComponentParameter(8, "data-lyra-move", "0");
        builder.AddComponentParameter(9, "data-lyra-col", column.Key);
        builder.CloseComponent();
    };

    private RenderFragment Arrow(LyraDataGridColumnDefinition<TItem> column, string name, int step) => builder =>
    {
        var text = grid.Text(step < 0 ? "GridColumnMoveLeft" : "GridColumnMoveRight", name);
        builder.OpenComponent<LyraButton>(0);
        builder.AddComponentParameter(1, nameof(LyraButton.Variant), LyraButtonVariant.Ghost);
        builder.AddComponentParameter(2, nameof(LyraButton.Size), LyraControlSize.Small);
        builder.AddComponentParameter(3, nameof(LyraButton.Class), "lyra-data-grid__chooser-move");
        builder.AddComponentParameter(4, nameof(LyraButton.Label), text);
        builder.AddComponentParameter(5, nameof(LyraButton.Disabled), !chooser.CanMove(column, step));
        builder.AddComponentParameter(6, nameof(LyraButton.OnClick), EventCallback.Factory.Create<MouseEventArgs>(grid, () => chooser.MoveAsync(column, step)));
        builder.AddComponentParameter(7, nameof(LyraButton.Icon), Icon(step < 0 ? LyraIconName.ArrowLeft : LyraIconName.ArrowRight));
        builder.AddComponentParameter(8, "title", text);
        builder.AddComponentParameter(9, "data-lyra-move", step.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.AddComponentParameter(10, "data-lyra-col", column.Key);
        builder.CloseComponent();
    };

    private static RenderFragment Icon(LyraIconName icon) => builder =>
    {
        builder.OpenComponent<LyraIcon>(0);
        builder.AddComponentParameter(1, nameof(LyraIcon.Name), icon);
        builder.CloseComponent();
    };
}
