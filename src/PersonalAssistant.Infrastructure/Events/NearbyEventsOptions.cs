namespace PersonalAssistant.Infrastructure.Events;

/// <summary>
/// Where the list of events near work is kept: a private JSON file on the volume,
/// gathered from the venues' official websites and refreshed by hand.
/// </summary>
public sealed class NearbyEventsOptions
{
    public const string SectionName = "NearbyEvents";

    public string? FilePath { get; set; }
}
