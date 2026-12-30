namespace PersonalAssistant.Core.Events;

public enum NearbyEventsStatus
{
    /// <summary>No events source is set up, so events are not part of the brief.</summary>
    NotConfigured,

    /// <summary>The source could not be read, so it is unknown whether there are events.</summary>
    Unavailable,

    /// <summary>The source was read. An empty list means a quiet day.</summary>
    Available
}
