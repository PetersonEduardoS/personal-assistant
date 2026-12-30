namespace PersonalAssistant.Core.Events;

/// <summary>A big event near work on the day of the brief. A null start means the time is not announced yet.</summary>
public sealed record NearbyEvent(string Name, string Venue, TimeOnly? Start);
