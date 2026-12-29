using PersonalAssistant.Core.Users;

namespace PersonalAssistant.Core.PersonalCalendars;

/// <summary>Reads the person's own calendars, such as Apple Calendar, through their published links. Read only.</summary>
public interface IPersonalCalendarProvider
{
    /// <summary>
    /// The events of the period in order, with repeated events expanded, or null when a calendar
    /// could not be read. Never throws for a feed problem, so a brief can still be sent.
    /// </summary>
    Task<IReadOnlyList<PersonalEvent>?> GetEventsAsync(
        UserProfile user,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default);
}
