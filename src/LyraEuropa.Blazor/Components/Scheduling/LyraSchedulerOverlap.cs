namespace LyraEuropa.Blazor.Components;

/// <summary>Two appointments that share some time, the one that starts first in <see cref="First"/>.</summary>
/// <param name="First">The appointment that starts first.</param>
/// <param name="Second">The appointment that starts inside it.</param>
public sealed record LyraSchedulerOverlap(LyraSchedulerAppointment First, LyraSchedulerAppointment Second)
{
    /// <summary>
    /// Finds every pair of appointments that share some time, with the rule the time grid of
    /// <see cref="LyraScheduler"/> draws: one ending when the other starts does not overlap it. The host
    /// calls it on the appointments it gives, to flag a conflict its own way.
    /// </summary>
    /// <param name="appointments">The appointments, in any order and any time zone.</param>
    /// <returns>The pairs, in the order their second appointment starts.</returns>
    public static IReadOnlyList<LyraSchedulerOverlap> Find(IEnumerable<LyraSchedulerAppointment> appointments)
    {
        ArgumentNullException.ThrowIfNull(appointments);

        var overlaps = new List<LyraSchedulerOverlap>();
        var open = new List<LyraSchedulerAppointment>();
        foreach (var appointment in appointments.OrderBy(item => item.Start).ThenBy(item => item.End))
        {
            open.RemoveAll(item => item.End <= appointment.Start);
            overlaps.AddRange(open.Where(item => item.Start < appointment.End).Select(item => new LyraSchedulerOverlap(item, appointment)));
            open.Add(appointment);
        }

        return overlaps;
    }
}
