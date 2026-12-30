using PersonalAssistant.Core.Events;

namespace PersonalAssistant.Core.Tests.Events;

internal sealed class FakeNearbyEventProvider(NearbyEvents? events = null) : INearbyEventProvider
{
    public List<DateOnly> RequestedDates { get; } = [];

    public Task<NearbyEvents> GetForDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        RequestedDates.Add(date);

        return Task.FromResult(events ?? NearbyEvents.WithEvents([]));
    }
}
