namespace PersonalAssistant.Core.Users;

/// <summary>
/// A person who can talk to the assistant.
/// </summary>
public sealed class UserProfile
{
    public string PhoneNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? ContextFilePath { get; set; }

    /// <summary>
    /// Link to the iCalendar feed with the user's work shifts (Findmyshift).
    /// It is a secret: anyone with the link can see the shifts.
    /// </summary>
    public string? ShiftsCalendarUrl { get; set; }

    /// <summary>
    /// Link to the iCalendar export of the user's college calendar (Moodle), with assignment deadlines.
    /// It is a secret: anyone with the link can see the calendar.
    /// </summary>
    public string? DeadlinesCalendarUrl { get; set; }

    /// <summary>
    /// People with the same household share the shopping list and other household things.
    /// Null means the user shares nothing.
    /// </summary>
    public string? Household { get; set; }

    /// <summary>The user's mailbox, read only. Null when the user has no email connected.</summary>
    public UserEmailSettings? Email { get; set; }

    /// <summary>Daily brief time in Dublin. Null disables automatic briefs for this user.</summary>
    public TimeOnly? MorningBriefTime { get; set; }

    /// <summary>
    /// Time in Dublin of the evening message about the next day. Null disables it.
    /// Turning the daily brief off in the chat stops this message too.
    /// </summary>
    public TimeOnly? EveningBriefTime { get; set; }

    /// <summary>
    /// Published iCalendar links of the user's own calendars, such as Apple Calendar.
    /// They are secrets: anyone with a link can see that calendar.
    /// </summary>
    public string[] PersonalCalendarUrls { get; set; } = [];

    /// <summary>Lets the user note what they spend in the chat and ask for totals. Only they see it.</summary>
    public bool TrackExpenses { get; set; }

    /// <summary>Private JSON file with the work recipes to study; one of them closes each morning brief.</summary>
    public string? RecipesFilePath { get; set; }

    /// <summary>Private structured routine. When set, computes the brief time instead of MorningBriefTime.</summary>
    public string? MorningBriefRoutineFilePath { get; set; }
}
