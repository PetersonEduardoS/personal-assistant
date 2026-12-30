namespace PersonalAssistant.Core.Events;

/// <summary>Big events (concerts, shows, matches) at the venues near work.</summary>
public interface INearbyEventProvider
{
    Task<NearbyEvents> GetForDateAsync(DateOnly date, CancellationToken cancellationToken = default);
}
