# Scheduling (Scheduling family)

The Scheduling family gathers what places items in time: the calendar (`LyraScheduler`, which
itself draws its three day, week and month views), the `LyraTimeline` timeline, the `LyraGantt` Gantt chart, the step progression
`LyraStepTimeline` and the cron expression editor `LyraCronEditor`. Everything is drawn in HTML and SVG; no position is set by the attribute
`style` or by a script: the timeline is placed by classes, the Gantt and the progression by
SVG geometry attributes.

## Calendar: `LyraScheduler`

```razor
<LyraScheduler Items="Rendezvous" @bind-Date="Jour" @bind-View="Vue"
               DayStart="new TimeOnly(6, 0)" DayEnd="new TimeOnly(22, 0)"
               OnAppointmentClick="Ouvrir" OnAppointmentMove="Deplacer" />
```

An appointment is a `LyraSchedulerAppointment`: `Id`, `Title`, `Start`, `End` (`DateTimeOffset`),
`Description` (under the title, in the day list) and `Class` (classes added to its element,
so that a host distinguishes some of them, for example billable hours).

| Parameter | Role |
| --- | --- |
| `Items` or `Load` | The appointments, given as a list or loaded for the visible period (cancellable, loading and failure displayed, Retry button). `LoadingContent` and `ErrorContent` (`RenderFragment<Exception>`) replace the indicator and the failure message; `OnLoadError` receives the exception. |
| `Date` / `DateChanged`, `View` / `ViewChanged` | The displayed day and the view (`LyraCalendarView`: `Day`, `Week`, `Month`, default `Month`); the header buttons change them. The calendar holds its own state, copied from these parameters when the host changes them: without binding, navigation works all the same. The previous and next buttons move forward by one day, seven days or one calendar month in `TimeZone` (the wall clock time is kept), never by 24 hours: a daylight saving change day counts 23 or 25. |
| `ShowViewPicker` | The day, week, month choice of the header (`true` by default, same parameter as `LyraGantt`). `false` removes it, keeps the previous, today and next buttons, and leaves `View` to the host that has its own bar. |
| `TimeZone`, `Culture` | The time zone where the appointments are drawn, and the culture (`CultureInfo?`) of the dates, of the first day of the week and of the texts; when null, the current culture. |
| `DayStart`, `DayEnd`, `SlotDuration` | With both bounds, the day and week views become a time grid of slots of `SlotDuration` (`TimeSpan`, one hour by default). A `DayEnd` earlier than `DayStart` crosses midnight; two equal bounds draw no grid. |
| `OnAppointmentClick` | Makes each appointment a button; receives the appointment as the host gave it. |
| `OnAppointmentMove` | Makes the appointments movable; receives a `LyraSchedulerAppointmentMove` (the original appointment, its new start and its new end). |
| `OnSlotClick` | Makes the free part of each slot (time grid) or of each day (week as a list, month, day as a list) a button; receives a `LyraSchedulerSlot` (`Start`, `End`, `Duration`), so that the host opens its creation dialog. Not set by default: no slot is a button. |
| `MarkPastSlots` | Hatches what is already past and dims its date: a slot of the grid as soon as its end has passed, a day (week as a list, month, day as a list) as soon as it precedes today. `false` by default. |
| `SlotHeight` | The height of a slot of the time grid (`LyraSchedulerSlotHeight`: `Standard`, default, or `Compact`, half, to see a long day on a large screen). A class of the root sets `--lyra-scheduler-slot-height`, which the cells read; the appointments are drawn as a percentage of their starting cell, so they follow without any other setting. In `Compact`, a block keeps the look it has at the same height in pixels: its title alone under two slots, its time and one title line under four (its time is then still read by assistive technologies and in the `title` of the block), without vertical margin. |
| `Orientation` | The direction of the time axis of the time grid of the day and week views (`LyraOrientation`: `Vertical`, default, time from top to bottom and one column per day; `Horizontal`, time along the line, the slot times as column headers and one line per day, each appointment drawn from its start to its end along its line). The root then carries the `lyra-scheduler--horizontal` class. A line has the height of its busiest chain of appointments (one lane per simultaneous appointment, eight at most); `SlotHeight` then sets the width of a slot, and a grid wider than its screen scrolls inside its box, the days staying in view, never the page. The month view and the lists without time grid do not change. Dragging and moving by button target the same cells in both directions: a drop reads the day and the slot of the cell under the pointer, so `OnAppointmentMove` receives the same start. The scheduler has no move by arrow keys: the tab order follows the line (day after day, slot after slot). |
| `DayHeaderFormat` | The .NET format (`string?`, for example `"dddd d MMM"`) of the header of each day of the time grid and of each day of the week as a list, applied with `Culture`. Null by default: abbreviated day and number (`ddd d`), as before. The month columns and the date of the day list do not change. |
| `ShowPeriodTitle` | Writes in the header, between the navigation and the view choice, the displayed period in the formats of `Culture`: the long date of a day ("mardi 3 novembre 2026"), the first and last days of a week ("2 au 8 novembre 2026"; the start loses the year it shares with the end, and the month in the languages that write it after the day), the month ("novembre 2026"). The title is announced (`aria-live="polite"`) at each navigation. False by default: the header does not change. |

The previous and next buttons of the header carry a `title` that names the period they lead to according to the view (previous or next day, week or month), in the culture of the calendar; their `aria-label` remains "Previous period" and "Next period".

The time grid is a table: one line per slot, one column per day. An appointment stays
in the cell where it starts and is drawn there over its duration, to the minute, going down over the
following lines (the position is computed on the wall clock time, aligned with the times of the lines). It
is cut at the edges of the grid; one that lies entirely outside keeps a short block in the first or
the last slot, and one that runs over a following displayed day resumes at the top of that column (with
`Load`, the host therefore also returns those that start before the requested range and extend into it), nothing
is hidden. A block measures at least half a slot to stay readable, and
no line in it is cut in height: under one slot it only displays its title on one line, under
two slots its time and one title line, with an ellipsis. The time is still read by
assistive technologies, and the `title` of the block gives the time range and the full title. The
current day is tinted and carries `aria-current="date"` in all views.

Under the strict CSP, no `style` attribute: the position and the height are written digit by
digit in hundredths of a slot by classes (`lyra-scheduler__at-*`, `lyra-scheduler__len-*`),
a finite set that the stylesheet adds up. The appointments that share time are placed side by
side (`lyra-scheduler__lanes-*`, `lyra-scheduler__lane-*`, eight columns at most, the last one being
shared beyond that). A very short block that overlaps nothing but would occupy the same height as a
neighbor also takes a column, without the overlap mark.

An appointment that overlaps another carries `lyra-scheduler__appointment--overlapping` (a dashed
warning outline) and a hidden text that names the others, heard by assistive
technologies. The host obtains the same pairs with `LyraSchedulerOverlap.Find(appointments)`, which
compares instants: two appointments that touch do not overlap. This calculation is pure and does
not depend on rendering; the host calls it on its data, and `Class` allows it to mark an
appointment itself according to its own rule. No event is raised during a drag: the move is only
reported on drop, and an overlap is observed after the host has applied it.

`ShowOverlaps="false"` removes this mark and this text (the side by side columns remain), for a
host whose overlap rule differs, for example a capacity of runners. The host that
computes its own overlaps fills in `LyraSchedulerAppointment.OverlapText`: this text replaces that
of the scheduler and marks the appointment, whatever `ShowOverlaps` (null or blank: mark of the
scheduler).

During a drag or a keyboard move, the blocks let the pointer through: a drop targets
the cell under the pointer, even when covered by a block.

With `DayEnd` earlier than `DayStart`, for example from 20:00 to 08:00, the column of a day carries its
evening and the following morning: an appointment at 01:00 on Tuesday is in Monday's column, and the
first slot of the new date is preceded by a heavier line (the top stroke of its line, or the end stroke of the preceding slot in `Horizontal`). The morning of the first displayed day
belongs to the previous column, which is not displayed. `Load` receives a range end extended
up to `DayEnd` on the day after the last day, `OnSlotClick` and `OnAppointmentMove` report the
real date. The day of the view remains the calendar day: at 02:00, "Today" goes to the night that
starts that same evening, not to the one in progress.

With `OnSlotClick`, each slot carries, under its appointments, a transparent button that covers its
cell: a click on an appointment remains its own, a click elsewhere in the cell (the date
included) activates the slot. The button is a real `<button>`, reached by Tab and activated by Enter
or Space, named by the date and time ("Nouveau rendez-vous : mardi 9 juin 2026 09:00", the date
alone for a whole day); hovered or focused, it takes a tint and shows a + mark. A slot of
the grid goes from its start to its start plus `SlotDuration`, the last one stopping at `DayEnd`; a whole
day goes from midnight to midnight. The bounds carry the offset of the calendar time zone on that day, like
a move. The buttons disappear while an appointment is picked up to be moved, and
come back afterwards. Since each slot is a tab stop, a week from 8 h to 18 h counts
70: there is no arrow key navigation between slots.

With `MarkPastSlots`, the past carries the `lyra-scheduler__past` class: diagonal hatching,
a pattern and not a color alone, readable by a person who does not distinguish hues, laid
over the tint of the current day or of a drop target. The present instant is read from the
host's `TimeProvider` (the system clock otherwise), in the calendar time zone: a test fixes
the time by registering its own `TimeProvider`. The slot in progress is not marked. The marking
is visual: the slot buttons stay active in the past, the host decides whether it accepts a
creation at a past date.

The calendar never modifies `Items`: a move is reported and the host applies it (and
saves it), the appointment staying in its place otherwise. It is done in two ways:

- **Drag and drop** onto a slot of the grid, or onto a day of the week as a list or of the month.
- **Without dragging**, with the keyboard, finger or mouse: the ⇄ button of the appointment ("Move
  Review") picks it up, each slot or day then displays a "Place here" button (named "Place
  here: Review, Wednesday 10 June 2026 10:00") that drops it there; Escape or "Cancel the move" puts it back. The appointment stays picked up when the
  period changes, so that an appointment can change week. Each step is announced by a
  live region.

A slot gives the new start; a day keeps the time of the appointment. The duration never changes,
and a drop at the place where it already starts reports nothing. The day view without grid offers no
destination. `lyra-scheduler.js` is loaded only if `OnAppointmentMove` is set, and only
gives the drag the data that some browsers require to start it, then marks the
root with `data-lyra-scheduler-carrying` in the task that follows `dragstart`, until `dragend` or the
drop; it writes no style. The blocks let the pointer through to the cells only under
this mark: a block that became transparent to the pointer during its `dragstart` sees its drag
abandoned by some Chromium builds (that of Playwright 1.63), and a one-hour block could then
not be placed on its own half hour.

In the time grid (day and week views, both orientations), the cell targeted by a drag carries the
usual dashed outline (`lyra-scheduler__drop`) and, when the drop would really move the appointment there, a
landing line: a separate element (`lyra-scheduler__drop-line`, positioned absolutely in the cell, without a one-sided
border or a `style` attribute), at the start time of the slot, across the whole width of the day column (across
the whole height of the day line in `Horizontal`), with the time next to it (`lyra-scheduler__drop-time`, formatted like
the slot headers, with `Culture`). It follows the pointer slot by slot, with the same rounding as the
drop, and disappears on drop and when the drag stops without a drop (Escape, drop outside the cells). A slot where the
drop would change nothing (the one where the appointment already starts) shows no line, just as it offers no
"Place here" button; the live region then says that the appointment stays in its place. The color reads the tokens
`--lyra-color-accent-fill` and `--lyra-color-on-accent-fill`, light and dark alike. When the drag leaves the scheduler,
`lyra-scheduler.js` sets `data-lyra-scheduler-outside` on the root (removed at the next `dragover` inside or at the end
of the drag) and the stylesheet masks the line: the last cell entered remains the target as long as the drag lasts.
A browser that does not give the destination of a `dragleave` also makes the line flicker between two cells,
until the `dragover` that follows. At each new slot, the live region announces "Release to move Review to Tuesday 9
June 2026 11:00" (text `SchedulerDropAt`, in the 24 languages), or that the appointment stays in its place; an
interrupted drag announces it too. No public parameter: the line is always there. The views without time grid (list, month)
keep the dashed outline only.

## Timeline: `LyraTimeline`

| Parameter | Role |
| --- | --- |
| `Layout` | `End` (default): the line runs along the start edge, the entries after it. `Start`: the line along the end edge, the entries before it, aligned against it. `AlternateEnd`: the line in the middle, the entries on either side, each in turn, the first on the end side. `AlternateStart`: likewise, the first on the start side. |
| `Label` | Accessible name of the timeline (`string?`, localized text by default). |

Each entry is a `LyraTimelineItem`: a title (`Title`, `string?`, heading level adjustable through `Level`), a date, or a date text in its place, and free content.

`ChildContent` of `LyraTimeline` receives the `LyraTimelineItem`s; that of `LyraTimelineItem` is the body of the entry. `DateText` (`string?`) is the date as the host says it ("yesterday"), shown in place of the formatted `Date`.

The sides follow the reading direction: `Start` is on the left in French, on the right in a language read
from right to left. The alternation is derived from the rank of the entry in the list by the stylesheet,
so that an entry inserted in the middle shifts the following ones without an extra rendering. The alternating
timeline is its own container (`container-type: inline-size`): narrower than 30rem, it
stacks its entries after the line, whatever the width of the window.

## Gantt: `LyraGantt`

```razor
<LyraGantt Tasks="Taches" @bind-View="Vue" @bind-Value="Choisie" OnTaskClick="Ouvrir" />
```

A task is a `LyraGanttTask`: `Id`, `Title`, `Start` and `End` (`DateOnly`, the last day
included), `Progress` (0 to 1), `Group`, `DependsOn` (identifiers of the tasks to finish before it) and
`ColorIndex` (rank in the chart palette).

| Parameter | Role |
| --- | --- |
| `Tasks` | The tasks, in row order. |
| `View` / `ViewChanged` | Zoom (`LyraCalendarView`, like `LyraScheduler.View`): `Day` (one column per day, weekends greyed), `Week` (default, ISO weeks, starting Monday) or `Month`. |
| `ShowViewPicker` | The day, week, month choice above the chart; without binding, the chart keeps the chosen zoom. |
| `ShowGroups` | Arranges the tasks under their group, each with a bar that covers its tasks; the tasks without a group come first. |
| `ShowDependencies` | An arrow from the end of each awaited task to the start of the task that awaits it; when the second one starts too early, the arrow comes back through the gap between the two rows. An unknown identifier is ignored. |
| `ShowToday` | A dotted line in the middle of today's column, read from the host's `TimeProvider` (the system clock otherwise) and converted into `TimeZone`. |
| `TimeZone` | The time zone that decides which day is today (`TimeZoneInfo`, the local time zone of the process by default, therefore that of the server in server rendering: to be filled in with that of the reader, like `LyraScheduler.TimeZone`). Never null. |
| `Value` / `ValueChanged` | The identifier (`string?`) of the chosen task: its bar is outlined and `aria-pressed`. A click, Enter or Space on another task chooses it and raises `ValueChanged`; without binding, the chart keeps the clicked task. |
| `OnTaskClick` | The task activated by click, Enter or Space, whether it is already chosen or not. |
| `Label`, `Culture` | Accessible name (`string?`, "Gantt chart" by default) and culture (`CultureInfo?`) of the months, week numbers and headers, and dates. |

The chart refuses, with an `ArgumentException` whose message names the fault, what it could not
draw: two tasks with the same `Id` (the identifier designates a task for `Value` and `DependsOn`) and a span of more than 36,500 days between the
first and the last date (a placeholder date `0001-01-01` next to real dates is the
usual cause: its header would count millions of cells). Dates close to the bounds of the calendar
(`0001-01-01`, `9999-12-31`) are drawn: the axis and its margins stop at the first and last day, and a bar
that touches the last day ends at the edge of the chart.

The axis covers the tasks with a margin: two days before and two after at day zoom, a whole
week on either side at week zoom, whole months at month zoom. A day measures 32, 14 or
4 pixels depending on the zoom: the chart widens and scrolls horizontally in its frame, the column of
names staying in place. The two columns share a fixed row height in pixels (36, header
44), repeated in the stylesheet. A label stays in its bar when it fits in it, otherwise it follows
the bar; a halo in the surface color keeps it readable on the filled part as on the grid.

Accessibility: each bar carries a real `<button>` placed by a `foreignObject`, reached by Tab,
activated natively by Enter and Space, named by its title, its dates, its progress and what it
awaits ("Server, from 14 September 2026 to 30 September 2026, 20% done, after User
interviews"). The drawing itself is hidden from assistive technologies.

## Step progression: `LyraStepTimeline`

The progression of a run, modelled on that of the pipelines of a consuming application: one line per step,
its name on the left, a grey track over the whole duration of the run, a colored bar at the place and
over the duration where the step ran, the duration on the right, and under the bars the list of the steps never
started ("Never started: Confirm, Record release"), named rather than drawn since they
took no time. The header carries `0s` and the total duration (`20m15`).

`Steps` (`IReadOnlyList<LyraStepTimelineStep>`) lists the steps, in the order in which the lines show them.

A step is a `LyraStepTimelineStep(Name, StartedAt, CompletedAt, Status, Secondary)`:
a null `StartedAt` puts it among those never started, a null `CompletedAt` with the `Running` status makes it
run up to the present instant (the host's `TimeProvider`, the system clock otherwise), `Secondary` puts its name in italics and grey
(preparation, cleanup). `LyraStepTimelineStatus` gives the color: `Success` success, `Failed`
danger, `Running` accent, `Skipped` and
`Cancelled` border.

`Columns` adds, to the right of the durations, columns of values aligned from one line to another
(`LyraStepTimelineColumn(Title, Value)`, with `Description` as a tooltip of the header): the usual
duration of a step, its last duration, what it consumed. A cell without a value stays empty in its
place; a column that no step fills is not drawn. Since the header is hidden from
assistive technologies, each value is read with its title ("Usual: 1m40").
`LyraStepTimelineStep.ExpectedDuration` makes the bar of a running step fill up to its usual
duration, then a second layer starting again from the left measures the overrun, full at twice the duration; the
proportion is read ("50% of the usual duration elapsed", "beyond the usual duration"). A
finished step has no fill.

The axis goes from the first start to the last end. A step that is too brief keeps 0.6% of the width to stay
visible, an end earlier than its start (clocks in disagreement) is brought back to a zero duration, and a
run without duration gives each bar the whole width. Durations are written as in a
log: `42s`, `3m05`, `1h20`. Each line announces its status and its start through a text reserved
for screen readers ("failed, started at 1m00, lasting 2m00").

## Cron expression: `LyraCronEditor`

```razor
<LyraCronEditor @bind-Value="Planification" Format="LyraCronFormat.WithSeconds" TimeZoneLabel="UTC" />
```

A cron expression editor bound to a `string` (`Value`/`ValueChanged`/`ValueExpression`, therefore in an `EditForm`
like the other fields). It is used to schedule a server restart or nightly pipelines
(`0 30 1 * * 1,5`, six fields with seconds, in UTC): a schedule is set without knowing the syntax,
and the syntax remains available.

| Parameter | Role |
| --- | --- |
| `Value` / `ValueChanged` | The expression. Null or empty: no schedule, no choice is selected, the editor shows "No schedule set" and the value does not change until a choice is made; "Every day" then writes midnight (`0 0 * * *`). The editor shows what the host holds: see "Refusing a value" below. |
| `Format` | `LyraCronFormat.Standard` (default): five fields (minute, hour, day of month, month, day of week). `LyraCronFormat.WithSeconds`: six fields, seconds first. A change of format immediately shows the last value passed by the host, read in the new format, even during a save or in place of an unfinished text; an expression of the other format is a displayed error, never rewritten. |
| `TimeZone` | The time zone (`TimeZoneInfo?`, UTC if null) in which the fields are read, therefore that of the next runs. |
| `TimeZoneLabel` | The name of the time zone written under the meaning of the schedule (`string?`); the identifier of `TimeZone` (`UTC` by default) if null. |
| `Label` | Names the group; when null, the label of the enclosing `LyraFormField` (through `aria-labelledby`), otherwise "Schedule". |
| `Disabled`, `ReadOnly` | Disables all the fields; or shows the schedule, its meaning and its runs without letting the expression change. |

`Id`, `Class`, `Size` and `PresetName` are those of `LyraInputBase` ([public-api-conventions.md](public-api-conventions.md)).

- **Simple choices** (a selection bar): every day at HH:MM; chosen days of the week (seven toggle
  buttons, in the order of the culture, at least one stays chosen) at HH:MM; every N hours at the wanted minute; one day
  of the month (1 to 31) at HH:MM. Each one displays only its settings and writes its expression as soon as it is chosen (`30 1 * * 1,5`,
  `0 */6 * * *`); with `WithSeconds` the seconds field is 0. N is 1, 2, 3, 4, 6, 8 or 12, the divisors of 24:
  `*/7` runs at 0, 7, 14 and 21 h then at midnight, three hours later, which is not "every 7 hours". A number
  out of bounds is brought back to the bound and the field shows the number retained.
- **Browsing the choices loses nothing**: the keyboard arrows select each choice on the way, as in any
  radio button group, and each one writes its expression. As long as no setting is modified, the starting expression is
  kept: coming back to "Advanced", or to the choice it came from, puts it back as it was written. Modifying a setting
  (an hour, a day) or typing a valid expression makes it the new starting expression; a number brought back to the one that
  was already retained modifies nothing.
- **Advanced**: the field of the raw expression, with the names of the fields in order. Each keystroke is read again;
  as long as the text is not a valid expression of the format, the error is displayed under the field (`role="alert"`, linked
  by `aria-describedby`, field marked `aria-invalid`) and **the bound value is not modified**. The `EditContext` of the form then carries
  the error: `EditForm` does not submit the old value in place of the displayed text. An invalid bound value is
  shown as is, with its error, kept, and also holds the form; a disabled or read-only editor
  does not hold it. A simple choice made after a keystroke starts from the settings of the last valid expression typed, or from
  the value that the host has passed since (it refused the expression, or changed the value while a text remained unfinished).
  After an unfinished text, a simple choice made during a save starts from the expression being saved.
- **What is shown is what the host holds**: when no save is running and the host has rendered, the choice, its
  settings, the expression, its meaning and the next runs all describe the value of the host; only an unfinished text is an
  exception: it is shown without meaning or runs and holds the form. Taking a choice therefore always writes
  the expression of the settings shown (or the starting one, which they come from), and passes it to the host if it differs from the host's.
- **Refusing a value**: the host does not assign it, or its `ValueChanged` fails. When the last `ValueChanged` in progress has finished,
  the editor shows the last value that the host passed to it since the choice or the keystroke: the old one if it refused, another one if it
  normalized it. A host that has not rendered since has refused nothing: its next rendering decides, or the failure of its handler.
  Nothing is written on the screen to say why: the message is up to the host.
  - An asynchronous host **returns its task** (`async Task`). As long as a save is running, the editor keeps what is chosen or typed,
    whatever the value that the host passes (with the same `Format`): the old one, that of an earlier save
    (normalized, or put back after a failure), or a value from elsewhere, which is therefore only shown at the end, if the host still holds it. The end of the last
    save decides, in whatever order they finish.
  - While a save is in progress, a host that assigns the value only at the end still holds the old one, and submitting the form
    then submits that old value: the host disables submission until the save has finished.
  - An optimistic host (it assigns, saves, then puts the old value back in case of failure) puts the old one back only if its value is still
    that of the save that fails, or reassigns its own when the next one succeeds: the editor shows at the end what the host holds.
  - Without the task (`async void`, or a task started without being awaited), `ValueChanged` finishes immediately: the value not yet assigned
    passes for a refusal and the old one comes back. Assigned later, it is shown as a value from elsewhere: if a simple choice
    writes it (`0 4 * * *`), the editor **leaves "Advanced" for that choice** and the field being typed in disappears.
  - An exception from the handler, immediate or late, goes to the enclosing `ErrorBoundary`, otherwise to the renderer (on Blazor Server, it
    then closes the circuit, like that of a click): a host that wants to keep the page catches it and displays its message.
- **An unfinished text is never cut off by a value from the host**: a typed text that is not yet an expression stays in its
  field and holds the form, whether the host passes the same value again or another one, during a save or not. Choosing a simple
  choice leaves it. A locked editor (`Disabled` or `ReadOnly`), where nobody can finish it, shows the value
  of the host in its place (during a save, the expression being saved); the text does not come back on unlocking. A
  change of `Format` also replaces the text with the value of the host. Without an unfinished text or a save in progress, a
  value changed by the host is shown immediately.
- **Putting the value of the host back** in place of an unfinished text: the host calls `EditContext.MarkAsUnmodified()` (or
  `MarkAsUnmodified(champ)`) and renders; the editor takes the value back and releases the form. Without `EditContext`, or to move to another
  record, it changes the `@key` of the editor.
  - Called **during a save**, `MarkAsUnmodified` does not replace the unfinished text: a handler that has just saved
    calls it too, and nothing distinguishes the two. At the end of the last save the editor keeps the text and marks its
    field as modified again (`OnFieldChanged` is therefore raised); a `MarkAsUnmodified` called afterwards is followed. To cancel without
    waiting, the host changes the `@key`. Without an unfinished text, the field stays unmodified.
- **Reading an existing expression**: an expression that a simple choice would write (give or take equivalences:
  `*/6`, `0,6,12,18` or `0-23/6` are "every 6 h"), is shown with that choice and its settings; any other expression
  selects "Advanced". Nothing is rewritten on reading.
- **Not for a Linux crontab**: the editor follows Cronos, where a day must match **both** day fields. Unix cron
  is satisfied with either one: `0 0 13 * 5` runs there every 13th **and** every Friday, whereas the editor announces only
  Fridays the 13th. Do not use it to write or review a crontab: the meaning and the next runs displayed would be wrong there.
- **Syntax read**, that of Cronos (compared with Cronos 0.13.0): `*` and its synonym `?`, alone or with a step (`*/n`), in all
  the fields; values, ranges `a-b`, lists, steps (`a-b/n`, `a/n`); a reversed range wraps around (`22-2`, `FRI-MON`,
  `NOV-FEB`); three-letter English names of months and days, `7` for Sunday. A star cannot be mixed into a list
  (`*,5` is refused). The fields are separated by spaces or tabs; a typed or pasted non-breaking space is
  replaced with an ordinary space. When both day fields are restricted, a day must match **both**:
  `0 0 13 * 5` is Friday the 13th, `0 3 1-7 * 0` the first Sunday of the month. The field by field reading says so in full words.
- **Syntax not read**: `L`, `L-3`, `LW`, `15W` (day of month), `5L`, `5#2` (day of week) and the macros
  (`@every_second`, `@every_minute`, `@hourly`, `@daily`, `@midnight`, `@weekly`, `@monthly`, `@yearly`, `@annually`). Cronos
  understands them: the editor therefore does not say that they are wrong, it says that the preview is unavailable. When already bound, such an
  expression is kept and the form submits; when typed, it is not written into the value and holds the
  form. The Cronos `H` (spreading), which requires a seed, is an error.
- **Meaning and next runs**: one sentence in the language of the interface (a complete sentence for the four choices,
  a field by field reading for a free expression) and the next five runs (`<time datetime>`), computed by
  the editor without a dependency (an internal reader, no added package) from the host's clock (`TimeProvider`),
  in `TimeZone`. The search covers about nine years: a rarer schedule shows fewer than five (two for
  `0 0 29 2 *`), or none. Daylight saving changes follow Cronos. A local time that does not exist (in Paris, the last
  Sunday of March) occurs at the first instant after the jump. In the repeated hour (the last Sunday of October), a fixed time
  (`30 2 * * *`) occurs only once, at its first instant, and an interval (a star, a range or a step in the
  seconds, minutes or hours: `30 * * * *`, `0 */2 * * *`) occurs on both passes. Dates and day
  names follow `CurrentCulture`, texts `CurrentUICulture` (the 24 languages of the package).
- **Accessibility**: a named group, the selection bar and the N hours one as `radiogroup`, named numeric fields ("Hours",
  "Minutes"), day buttons with `aria-pressed` and the full name of the day, a sentence in `role="status"`.
  No inline style; the layout wraps in a narrow container.

## Proofs and limits

- bUnit tests: `TimelineLayoutTests`, `GanttComponentTests` (range, rows and groups, bars,
  arrows, headers, today line, named buttons, unbound zoom), `StepTimelineComponentTests`
  (placement, minimum width, degenerate cases, formats, rendering), `StepTimelineColumnsTests` (columns,
  fill and overrun, statuses).
- Renderings checked in Chromium without a server, on static pages produced by bUnit with the
  real stylesheet: the four layouts of the timeline (and their fallback below 30rem), the Gantt at week
  zoom in light and dark, the successful progression.
- The Gantt does not scroll its frame to today on opening, for lack of a script; its
  labels are placed on an estimated character width, not a measured one.
