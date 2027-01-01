using System.Text.Json;
using Cloud5mins.ShortenerTools.Core.Domain;

namespace Cloud5mins.ShortenerTools.TinyBlazorAdmin.Tests;

public class ShortUrlEntityTests
{
    // Table storage only fills SchedulesPropertyRaw; Schedules has to be read from it.
    private static ShortUrlEntity FromStorage(params Schedule[] schedules) => new()
    {
        PartitionKey = "a",
        RowKey = "abc",
        Url = "https://example.com",
        SchedulesPropertyRaw = JsonSerializer.Serialize(schedules)
    };

    private static Schedule ScheduleBetween(DateTime start, DateTime end) => new()
    {
        Start = start,
        End = end,
        AlternativeUrl = "https://example.com/alternative",
        Cron = "* * * * *",
        DurationMinutes = 60
    };

    [Fact]
    public void Schedules_AreReadFromStorage()
    {
        var url = FromStorage(ScheduleBetween(new DateTime(2026, 1, 1), new DateTime(2026, 2, 1)));

        var schedule = Assert.Single(url.Schedules);
        Assert.Equal(new DateTime(2026, 1, 1), schedule.Start);
        Assert.Equal(new DateTime(2026, 2, 1), schedule.End);
        Assert.Equal("https://example.com/alternative", schedule.AlternativeUrl);
        Assert.Equal("* * * * *", schedule.Cron);
        Assert.Equal(60, schedule.DurationMinutes);
    }

    [Fact]
    public void Schedules_AreEmptyWhenNothingIsStored()
    {
        Assert.Empty(new ShortUrlEntity().Schedules);
    }

    [Fact]
    public void ActiveUrl_UsesActiveScheduleFromStorage()
    {
        var url = FromStorage(ScheduleBetween(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1)));

        Assert.Equal("https://example.com/alternative", url.ActiveUrl);
    }

    [Fact]
    public void ActiveUrl_IgnoresExpiredScheduleFromStorage()
    {
        var url = FromStorage(ScheduleBetween(DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1)));

        Assert.Equal("https://example.com", url.ActiveUrl);
    }

    [Theory]
    [InlineData("")]
    [InlineData("every day")]
    public void ActiveUrl_IgnoresScheduleWithInvalidCron(string cron)
    {
        var schedule = ScheduleBetween(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        schedule.Cron = cron;

        Assert.Equal("https://example.com", FromStorage(schedule).ActiveUrl);
    }
}
