using Ical.Net.DataTypes;
using Microsoft.Extensions.Logging;
using PersonalAssistant.Core.PersonalCalendars;
using PersonalAssistant.Core.Users;
using PersonalAssistant.Infrastructure.Calendars;
using IcalEvent = Ical.Net.CalendarComponents.CalendarEvent;

namespace PersonalAssistant.Infrastructure.PersonalCalendars;

/// <summary>
/// Reads published calendar links (iCloud "Public Calendar"). Personal calendars have repeated and all-day
/// events, which <see cref="CalendarFeedReader"/> does not support, so they are read with Ical.Net.
/// </summary>
public sealed class CalendarFeedPersonalCalendarProvider(
    CalendarFeedClient client,
    TimeZoneInfo timeZone,
    ILogger<CalendarFeedPersonalCalendarProvider> logger) : IPersonalCalendarProvider
{
    public async Task<IReadOnlyList<PersonalEvent>?> GetEventsAsync(
        UserProfile user,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default)
    {
        var events = new List<PersonalEvent>();

        try
        {
            foreach (var url in user.PersonalCalendarUrls)
            {
                events.AddRange(Read(await client.GetTextAsync(url, cancellationToken), fromDate, toDate));
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The link is a secret, so only the failure type is logged.
            logger.LogWarning("Could not read the personal calendar of {UserName}: {FailureType}, HTTP {StatusCode}",
                user.Name, exception.GetType().Name, (exception as HttpRequestException)?.StatusCode);

            return null;
        }

        return events.OrderBy(item => item.Date).ThenBy(item => item.Start ?? TimeOnly.MinValue).ToList();
    }

    private IEnumerable<PersonalEvent> Read(string text, DateOnly fromDate, DateOnly toDate)
    {
        var calendar = Ical.Net.Calendar.Load(text) ?? throw new FormatException("The calendar is empty.");

        // A day of margin on both sides covers other time zones; the exact days are checked below.
        var occurrences = calendar
            .GetOccurrences<IcalEvent>(new CalDateTime(fromDate.AddDays(-1)))
            .TakeWhile(occurrence => occurrence.Period.StartTime.Date <= toDate.AddDays(1));

        foreach (var occurrence in occurrences)
        {
            var source = (IcalEvent)occurrence.Source;

            if (string.Equals(source.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var allDay = !occurrence.Period.StartTime.HasTime;
            var start = ToLocal(occurrence.Period.StartTime);
            var end = occurrence.Period.EffectiveEndTime is { } endTime ? ToLocal(endTime) : start;
            var firstDay = DateOnly.FromDateTime(start);

            // The end is exclusive: an event that finishes at midnight does not reach the next day.
            var lastDay = end > start ? DateOnly.FromDateTime(end.AddTicks(-1)) : firstDay;
            var title = string.IsNullOrWhiteSpace(source.Summary) ? "Sem título" : source.Summary.Trim();

            for (var day = firstDay < fromDate ? fromDate : firstDay; day <= lastDay && day <= toDate; day = day.AddDays(1))
            {
                // A day in the middle of a long event has no time of its own.
                var fillsDay = allDay || (day != firstDay && day != lastDay);

                yield return new PersonalEvent(
                    day,
                    fillsDay ? null : day == firstDay ? TimeOnly.FromDateTime(start) : TimeOnly.MinValue,
                    fillsDay ? null : day == lastDay ? TimeOnly.FromDateTime(end) : TimeOnly.MinValue,
                    title,
                    source.Location?.Trim());
            }
        }
    }

    /// <summary>All-day and floating times have no time zone: they already are the person's local time.</summary>
    private DateTime ToLocal(CalDateTime time) =>
        time.HasTime && !time.IsFloating
            ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(time.AsUtc, DateTimeKind.Utc), timeZone)
            : time.Value;
}
