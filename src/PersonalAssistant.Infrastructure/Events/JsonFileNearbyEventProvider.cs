using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using PersonalAssistant.Core.Events;

namespace PersonalAssistant.Infrastructure.Events;

/// <summary>
/// Reads the events near work from a JSON file gathered from the venues' official websites.
/// A theatre run is one entry with a first and last date. Days after the date the list covers
/// are treated as unknown, so an old file never makes a busy day look quiet.
/// </summary>
public sealed class JsonFileNearbyEventProvider(
    NearbyEventsOptions options,
    ILogger<JsonFileNearbyEventProvider> logger) : INearbyEventProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<NearbyEvents> GetForDateAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(options.FilePath))
        {
            return NearbyEvents.NotConfigured;
        }

        try
        {
            await using var stream = File.OpenRead(options.FilePath);
            var file = await JsonSerializer.DeserializeAsync<EventsFile>(stream, JsonOptions, cancellationToken)
                ?? throw new JsonException("The events file is empty.");

            var coveredUntil = ParseDate(file.CoveredUntil);

            if (date > coveredUntil)
            {
                logger.LogWarning("The events file only covers until {CoveredUntil}.", file.CoveredUntil);
                return NearbyEvents.Unavailable;
            }

            var events = (file.Events ?? [])
                .Where(entry => Covers(entry, date))
                .Select(entry => new NearbyEvent(
                    Required(entry.Name),
                    Required(entry.Venue),
                    string.IsNullOrWhiteSpace(entry.Time) ? null : TimeOnly.ParseExact(entry.Time, "HH:mm", CultureInfo.InvariantCulture)))
                .Distinct()
                .OrderBy(nearbyEvent => nearbyEvent.Start is null)
                .ThenBy(nearbyEvent => nearbyEvent.Start)
                .ToList();

            return NearbyEvents.WithEvents(events);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or FormatException)
        {
            logger.LogWarning("The events file could not be read ({Error}).", exception.GetType().Name);
            return NearbyEvents.Unavailable;
        }
    }

    /// <summary>A single date, or a run from its first to its last date (both included).</summary>
    private static bool Covers(EventEntry entry, DateOnly date)
    {
        if (!string.IsNullOrWhiteSpace(entry.Date))
        {
            return ParseDate(entry.Date) == date;
        }

        return ParseDate(entry.From) <= date && date <= ParseDate(entry.To);
    }

    private static DateOnly ParseDate(string? value) =>
        DateOnly.ParseExact(value ?? string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Required(string? value) =>
        string.IsNullOrWhiteSpace(value) ? throw new JsonException("An event is missing its name or venue.") : value;

    private sealed record EventsFile(string? CoveredUntil, List<EventEntry>? Events);

    private sealed record EventEntry(string? Name, string? Venue, string? Date, string? From, string? To, string? Time);
}
