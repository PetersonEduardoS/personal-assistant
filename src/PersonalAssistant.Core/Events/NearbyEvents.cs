namespace PersonalAssistant.Core.Events;

/// <summary>
/// The big events near work on one day, or the reason they are not known.
/// </summary>
public sealed class NearbyEvents
{
    private NearbyEvents(NearbyEventsStatus status, IReadOnlyList<NearbyEvent> events)
    {
        Status = status;
        Events = events;
    }

    public static NearbyEvents NotConfigured { get; } = new(NearbyEventsStatus.NotConfigured, []);

    public static NearbyEvents Unavailable { get; } = new(NearbyEventsStatus.Unavailable, []);

    public NearbyEventsStatus Status { get; }

    public IReadOnlyList<NearbyEvent> Events { get; }

    public static NearbyEvents WithEvents(IReadOnlyList<NearbyEvent> events) =>
        new(NearbyEventsStatus.Available, events);
}
