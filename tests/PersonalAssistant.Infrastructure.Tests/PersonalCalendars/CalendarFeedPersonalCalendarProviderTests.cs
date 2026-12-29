using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using PersonalAssistant.Core.PersonalCalendars;
using PersonalAssistant.Core.Users;
using PersonalAssistant.Infrastructure.Calendars;
using PersonalAssistant.Infrastructure.PersonalCalendars;
using PersonalAssistant.Infrastructure.Tests.Calendars;
using PersonalAssistant.Infrastructure.Tests.Claude;

namespace PersonalAssistant.Infrastructure.Tests.PersonalCalendars;

public class CalendarFeedPersonalCalendarProviderTests
{
    private static readonly DateOnly Monday = new(2027, 4, 5);

    private static readonly UserProfile Ray = new() { Name = "Ray", PersonalCalendarUrls = ["webcal://example.com/secret"] };

    [Fact]
    public async Task GetEventsAsync_ExpandsAWeeklyEvent_KeepingLocalTimeInSummer_WithoutTheRemovedDay()
    {
        // Created in winter; every Monday 09:00 in Dublin, which is 08:00 UTC in April.
        var feed = CalendarFeeds.Calendar(CalendarFeeds.Event(
            "DTSTART;TZID=Europe/Dublin:20270104T090000", "DTEND;TZID=Europe/Dublin:20270104T100000",
            "RRULE:FREQ=WEEKLY", "EXDATE;TZID=Europe/Dublin:20270412T090000", "SUMMARY:Aula"));

        var events = await Read(feed, Monday, Monday.AddDays(14));

        Assert.Equal(
            [new(Monday, new(9, 0), new(10, 0), "Aula"), new(Monday.AddDays(14), new(9, 0), new(10, 0), "Aula")],
            events);
    }

    [Fact]
    public async Task GetEventsAsync_UsesTheChangedTime_OfOneOccurrence()
    {
        var feed = CalendarFeeds.Calendar(
            "BEGIN:VEVENT\r\nUID:a\r\nDTSTAMP:20270101T000000Z\r\nDTSTART;TZID=Europe/Dublin:20270329T090000\r\n" +
            "DTEND;TZID=Europe/Dublin:20270329T100000\r\nRRULE:FREQ=WEEKLY\r\nSUMMARY:Aula\r\nEND:VEVENT",
            "BEGIN:VEVENT\r\nUID:a\r\nDTSTAMP:20270101T000000Z\r\nRECURRENCE-ID;TZID=Europe/Dublin:20270405T090000\r\n" +
            "DTSTART;TZID=Europe/Dublin:20270405T140000\r\nDTEND;TZID=Europe/Dublin:20270405T150000\r\nSUMMARY:Aula\r\nEND:VEVENT");

        Assert.Equal([new(Monday, new(14, 0), new(15, 0), "Aula")], await Read(feed, Monday, Monday));
    }

    [Fact]
    public async Task GetEventsAsync_ReadsAllDayFloatingAndUtcEvents_AndSkipsOtherDays()
    {
        var feed = CalendarFeeds.Calendar(
            CalendarFeeds.Event("DTSTART:20270405T170000Z", "DTEND:20270405T180000Z", "SUMMARY:Médica", "LOCATION:Clínica"),
            CalendarFeeds.Event("DTSTART:20270405T100000", "DTEND:20270405T110000", "SUMMARY:Livre de fuso"),
            CalendarFeeds.Event("DTSTART;VALUE=DATE:20270404", "DTEND;VALUE=DATE:20270406", "SUMMARY:Viagem"),
            CalendarFeeds.Event("DTSTART;VALUE=DATE:20270404", "DTEND;VALUE=DATE:20270405", "SUMMARY:Domingo"),
            CalendarFeeds.Event("DTSTART:20270406T090000Z", "DTEND:20270406T100000Z", "SUMMARY:Terça"));

        Assert.Equal(
            [
                new(Monday, null, null, "Viagem"),
                new(Monday, new(10, 0), new(11, 0), "Livre de fuso"),
                new(Monday, new(18, 0), new(19, 0), "Médica", "Clínica")
            ],
            await Read(feed, Monday, Monday));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "")]
    [InlineData(HttpStatusCode.OK, "")]
    [InlineData(HttpStatusCode.OK, "<html>Sign in</html>")]
    public async Task GetEventsAsync_ReturnsNull_InsteadOfAFreeDay_WhenTheCalendarCannotBeRead(HttpStatusCode status, string body)
    {
        Assert.Null(await Read(body, Monday, Monday, status));
    }

    private static Task<IReadOnlyList<PersonalEvent>?> Read(
        string feed, DateOnly from, DateOnly to, HttpStatusCode status = HttpStatusCode.OK) =>
        new CalendarFeedPersonalCalendarProvider(
            new CalendarFeedClient(new HttpClient(new FakeHttpMessageHandler(status, feed))),
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Dublin"),
            NullLogger<CalendarFeedPersonalCalendarProvider>.Instance).GetEventsAsync(Ray, from, to);
}
