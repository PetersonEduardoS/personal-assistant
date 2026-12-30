using Microsoft.Extensions.Logging.Abstractions;
using PersonalAssistant.Core.Events;
using PersonalAssistant.Infrastructure.Events;

namespace PersonalAssistant.Infrastructure.Tests.Events;

public sealed class JsonFileNearbyEventProviderTests : IDisposable
{
    private static readonly DateOnly Saturday = new(2027, 1, 23);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"events-{Guid.NewGuid():N}.json");

    public void Dispose() => File.Delete(_path);

    private const string Events = """
        {
          "coveredUntil": "2027-12-31",
          "events": [
            { "name": "Mrs. Doubtfire", "venue": "Bord Gáis Energy Theatre", "from": "2027-01-20", "to": "2027-01-30" },
            { "name": "Two Door Cinema Club", "venue": "3Arena", "date": "2027-01-23", "time": "18:30" },
            { "name": "Leinster v Toulouse", "venue": "Aviva Stadium", "date": "2027-01-23", "time": "15:15" },
            { "name": "Two Door Cinema Club", "venue": "3Arena", "date": "2027-01-23", "time": "18:30" },
            { "name": "Adam Cohen", "venue": "3Arena", "date": "2027-01-29", "time": "18:30" }
          ]
        }
        """;

    [Fact]
    public async Task GetForDateAsync_IsNotConfigured_WithoutAFile()
    {
        var events = await CreateProvider(filePath: null).GetForDateAsync(Saturday);

        Assert.Equal(NearbyEventsStatus.NotConfigured, events.Status);
    }

    [Fact]
    public async Task GetForDateAsync_ReadsTheDaysEvents_AndTheRunsOnThatDay_InOrder_WithoutRepeats()
    {
        await File.WriteAllTextAsync(_path, Events);

        var events = await CreateProvider().GetForDateAsync(Saturday);

        Assert.Equal(NearbyEventsStatus.Available, events.Status);
        Assert.Equal(
            new[]
            {
                new NearbyEvent("Leinster v Toulouse", "Aviva Stadium", new TimeOnly(15, 15)),
                new NearbyEvent("Two Door Cinema Club", "3Arena", new TimeOnly(18, 30)),
                new NearbyEvent("Mrs. Doubtfire", "Bord Gáis Energy Theatre", null)
            },
            events.Events);
    }

    [Fact]
    public async Task GetForDateAsync_IncludesTheFirstAndLastDayOfARun()
    {
        await File.WriteAllTextAsync(_path, Events);

        Assert.Contains((await CreateProvider().GetForDateAsync(new DateOnly(2027, 1, 20))).Events, e => e.Name == "Mrs. Doubtfire");
        Assert.Contains((await CreateProvider().GetForDateAsync(new DateOnly(2027, 1, 30))).Events, e => e.Name == "Mrs. Doubtfire");
        Assert.DoesNotContain((await CreateProvider().GetForDateAsync(new DateOnly(2027, 1, 31))).Events, e => e.Name == "Mrs. Doubtfire");
    }

    [Fact]
    public async Task GetForDateAsync_ReturnsNoEvents_OnAQuietDay()
    {
        await File.WriteAllTextAsync(_path, Events);

        var events = await CreateProvider().GetForDateAsync(new DateOnly(2027, 3, 3));

        Assert.Equal(NearbyEventsStatus.Available, events.Status);
        Assert.Empty(events.Events);
    }

    [Fact]
    public async Task GetForDateAsync_IsUnavailable_AfterTheDateTheFileCovers()
    {
        await File.WriteAllTextAsync(_path, Events);

        var events = await CreateProvider().GetForDateAsync(new DateOnly(2028, 1, 1));

        Assert.Equal(NearbyEventsStatus.Unavailable, events.Status);
    }

    [Fact]
    public async Task GetForDateAsync_IsUnavailable_WhenTheFileIsMissing()
    {
        var events = await CreateProvider().GetForDateAsync(Saturday);

        Assert.Equal(NearbyEventsStatus.Unavailable, events.Status);
    }

    [Fact]
    public async Task GetForDateAsync_IsUnavailable_WhenTheFileIsMalformed()
    {
        await File.WriteAllTextAsync(_path, "{ \"events\": [ ");

        var events = await CreateProvider().GetForDateAsync(Saturday);

        Assert.Equal(NearbyEventsStatus.Unavailable, events.Status);
    }

    [Fact]
    public async Task GetForDateAsync_IsUnavailable_WhenAnEventHasNoVenue()
    {
        await File.WriteAllTextAsync(_path, """
            { "coveredUntil": "2027-12-31", "events": [ { "name": "Mystery", "date": "2027-01-23" } ] }
            """);

        var events = await CreateProvider().GetForDateAsync(Saturday);

        Assert.Equal(NearbyEventsStatus.Unavailable, events.Status);
    }

    private JsonFileNearbyEventProvider CreateProvider(string? filePath = "") =>
        new(
            new NearbyEventsOptions { FilePath = filePath == "" ? _path : filePath },
            NullLogger<JsonFileNearbyEventProvider>.Instance);
}
