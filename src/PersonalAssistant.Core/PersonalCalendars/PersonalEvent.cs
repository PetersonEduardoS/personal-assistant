namespace PersonalAssistant.Core.PersonalCalendars;

/// <summary>One event on one day of the person's own calendar, in Dublin time. No start time means all day.</summary>
public sealed record PersonalEvent(DateOnly Date, TimeOnly? Start, TimeOnly? End, string Title, string? Location = null);
