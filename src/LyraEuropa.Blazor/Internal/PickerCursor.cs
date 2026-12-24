namespace LyraEuropa.Blazor.Components;

/// <summary>
/// The month the calendar of a picker shows and the day that holds its keyboard focus. The date picker and the date and
/// time picker share it, so that typing, opening and moving in the grid keep the two together the same way.
/// </summary>
internal sealed class PickerCursor
{
    /// <summary>Any day of the month on screen.</summary>
    internal DateOnly VisibleMonth { get; private set; }

    /// <summary>The day the arrows move from.</summary>
    internal DateOnly FocusedDate { get; private set; }

    /// <summary>Gives the focus to <paramref name="day"/> and shows its month.</summary>
    internal void MoveTo(DateOnly day)
    {
        FocusedDate = day;
        VisibleMonth = day;
    }

    /// <summary>Shows the month <paramref name="step"/> months away, the focused day moved with it and kept within the bounds.</summary>
    internal void StepMonth(int step, DateOnly? minimum, DateOnly? maximum) =>
        (VisibleMonth, FocusedDate) = PickerCalendar.StepMonth(VisibleMonth, FocusedDate, step, minimum, maximum);
}
