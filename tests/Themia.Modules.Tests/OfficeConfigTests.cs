using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Storage;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-563] The calendar and contacts configs through the real state boundary: a garbled value never
/// refuses the file, and the current shape round-trips.
/// </summary>
public sealed class OfficeConfigTests
{
    private static JsonNode StateWith(WidgetId kind, string configJson)
    {
        var state = AppState.CreateDefault();
        state.Views[0].Widgets.Add(WidgetInstance.Create(kind, new FracRect(0.1, 0.1, 0.2, 0.2)));
        state.Views[0].Widgets.Add(WidgetInstance.Create(new WidgetId("clock"), new FracRect(0.5, 0.1, 0.2, 0.2)));

        var document = JsonNode.Parse(SettingsTransfer.Serialize(state))!;
        var widget = document["views"]![0]!["widgets"]!.AsArray().First(w => w!["config"]!["kind"]!.GetValue<string>() == kind.Value)!;
        widget["config"] = JsonNode.Parse(configJson);
        return document;
    }

    private static T ConfigOf<T>(ParseResult parsed, WidgetId kind)
        where T : WidgetConfig
        => Assert.IsType<T>(parsed.State!.Views[0].Widgets.First(w => w.Kind == kind).Config);

    [Fact]
    public void S563_GarbledValuesFallBackInsteadOfRefusingTheFile()
    {
        var calendar = StateDocument.Parse(StateWith(new WidgetId("calendar"),
            """{"kind":"calendar","accountIds":"nope","calendars":{"a":"x","b":["c1",7]},"calendarColors":{"k":5,"j":"#123456"},"weekStart":3}""").ToJsonString());

        Assert.Equal(ParseRefusal.None, calendar.Refusal);
        var c = ConfigOf<CalendarWidgetConfig>(calendar, new WidgetId("calendar"));
        Assert.Empty(c.AccountIds);
        Assert.Equal(["c1"], c.Calendars["b"]);
        Assert.Empty(c.Calendars["a"]);
        Assert.Equal("#123456", Assert.Single(c.CalendarColors).Value);

        var agenda = StateDocument.Parse(StateWith(new WidgetId("calendarAgenda"), """{"kind":"calendarAgenda","agendaCount":900}""").ToJsonString());
        Assert.Equal(ParseRefusal.None, agenda.Refusal);
        Assert.Equal(100, ConfigOf<CalendarAgendaConfig>(agenda, new WidgetId("calendarAgenda")).AgendaCount);

        var contacts = StateDocument.Parse(StateWith(new WidgetId("contacts"),
            """{"kind":"contacts","style":"tiles","hiddenParts":["Note","Note"],"count":-4}""").ToJsonString());

        Assert.Equal(ParseRefusal.None, contacts.Refusal);
        var k = ConfigOf<ContactsConfig>(contacts, new WidgetId("contacts"));
        Assert.Equal(Themia.Sdk.Items.ItemStyle.DenseList, k.Style);
        Assert.Equal([Themia.Sdk.Items.ItemPart.Note], k.HiddenParts);
        Assert.Equal(5, k.Count);
    }

    [Fact]
    public void S561_CurrentShapeRoundTrips()
    {
        var state = AppState.CreateDefault();
        var widget = WidgetInstance.Create(new WidgetId("calendarYear"), new FracRect(0.1, 0.1, 0.2, 0.2));
        widget.Id = "year";
        widget.Config = new CalendarYearConfig
        {
            HiddenParts = [],
            AccountIds = ["google:1"],
            Calendars = new() { ["google:1"] = ["work@group.calendar.google.com"] },
            CalendarColors = new() { ["work@group.calendar.google.com"] = "#ff9660" },
            ShowBirthdays = false,
        };
        state.Views[0].Widgets.Add(widget);
        var agenda = WidgetInstance.Create(new WidgetId("calendarAgenda"), new FracRect(0.4, 0.1, 0.2, 0.2));
        agenda.Id = "agenda";
        agenda.Config = new CalendarAgendaConfig { AgendaCount = 7 };
        state.Views[0].Widgets.Add(agenda);

        var json = SettingsTransfer.Serialize(state);

        var parsed = StateDocument.Parse(json);
        T Of<T>(string id) => Assert.IsType<T>(parsed.State!.Views[0].Widgets.First(w => w.Id == id).Config);
        var back = Of<CalendarYearConfig>("year");
        Assert.Equal(["google:1"], back.AccountIds);
        Assert.Equal(["work@group.calendar.google.com"], back.Calendars["google:1"]);
        Assert.Equal("#ff9660", back.CalendarColors["work@group.calendar.google.com"]);
        Assert.Equal(CalendarStyle.Year, back.Layout);
        Assert.True(back.DrawsNumbers);
        Assert.False(back.ShowBirthdays);
        Assert.Equal(7, Of<CalendarAgendaConfig>("agenda").AgendaCount);
        Assert.DoesNotContain(parsed.Repairs, r => r.Contains("calendar", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("calendar", "month", CalendarStyle.Month)]
    [InlineData("calendarWeek", null, CalendarStyle.Week)]
    [InlineData("calendarStrip", null, CalendarStyle.Week)]
    [InlineData("calendarDay", "list", CalendarStyle.Day)]
    [InlineData("calendarYear", null, CalendarStyle.Year)]
    [InlineData("calendarAgenda", null, CalendarStyle.Agenda)]
    public void S17683_each_calendar_kind_stores_its_own_style_and_draws_its_span(string kind, string? style, CalendarStyle layout)
    {
        var config = Assert.IsAssignableFrom<CalendarKindConfig>(WidgetConfig.CreateDefault(new WidgetId(kind)));
        Assert.Equal(layout, config.Layout);
        Assert.Equal(layout, Assert.IsAssignableFrom<CalendarKindConfig>(config.Clone()).Layout);

        var json = System.Text.Json.JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        using (var document = System.Text.Json.JsonDocument.Parse(json))
        {
            Assert.Equal(kind, document.RootElement.GetProperty("kind").GetString());
            Assert.Equal(style, document.RootElement.TryGetProperty("style", out var s) ? s.GetString() : null);
            Assert.False(document.RootElement.TryGetProperty("layout", out _));
        }

        var back = Assert.IsAssignableFrom<CalendarKindConfig>(System.Text.Json.JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal(layout, back.Layout);
        Assert.Empty(back.Repair());
    }

    [Fact]
    public void S17684_the_months_styles_are_dots_then_events()
        => Assert.Equal(["month", "events"], Themia.Core.Widgets.WidgetStyles.For(new WidgetId("calendar")).Select(s => s.Name));

    [Fact]
    public void S3640_an_unknown_calendar_style_is_repaired_to_the_first()
    {
        var parsed = StateDocument.Parse(StateWith(new WidgetId("calendar"), """{"kind":"calendar","style":"fortnight"}""").ToJsonString());

        Assert.Equal(ParseRefusal.None, parsed.Refusal);
        Assert.Equal(MonthStyle.Month, ConfigOf<CalendarWidgetConfig>(parsed, new WidgetId("calendar")).Style);
        Assert.Contains(parsed.Repairs, r => r.Contains("style unknown", StringComparison.Ordinal));
    }

    public static TheoryData<string, string[]> KindKeys() => new()
    {
        { "calendar", ["style"] },
        { "calendarWeek", ["weekFrom"] },
        { "calendarStrip", ["weekFrom", "weekRows"] },
        { "calendarDay", ["style", "rows"] },
        { "calendarYear", ["hiddenParts"] },
        { "calendarAgenda", ["agendaCount", "agendaDays", "rows", "lines"] },
    };

    [Theory]
    [MemberData(nameof(KindKeys))]
    public void S3641_each_calendar_stores_the_shared_keys_and_its_own(string kind, string[] own)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(WidgetInstance.Create(new WidgetId(kind), new FracRect(0.1, 0.1, 0.2, 0.2)).Config, StateJson.WidgetConfig);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        string[] names = [.. document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)];

        // [S-3770] No calendar stores a week start: it is the shared regional setting.
        Assert.Equal([.. new[] { "kind", "accountIds", "calendars", "calendarColors", "showBirthdays" }.Concat(own).Order(StringComparer.Ordinal)], names);
    }

    public static TheoryData<WidgetConfig, CalendarSetting[]> KindSettings() => new()
    {
        { new CalendarWidgetConfig(), [] },
        { new CalendarWidgetConfig { Style = MonthStyle.Events }, [] },
        { new CalendarDayConfig(), [CalendarSetting.DayRows] },
        { new CalendarDayConfig { Style = DayStyle.Timeline }, [] },
        { new CalendarYearConfig(), [] },
        { new CalendarWeekConfig(), [CalendarSetting.WeekFrom] },
        { new CalendarStripConfig(), [CalendarSetting.WeekFrom, CalendarSetting.WeekRows] },
        { new CalendarAgendaConfig(), [CalendarSetting.AgendaRange, CalendarSetting.AgendaCount, CalendarSetting.AgendaRows] },
    };

    [Theory]
    [MemberData(nameof(KindSettings))]
    public void S3641_each_kind_and_style_shows_only_its_own_settings(WidgetConfig config, CalendarSetting[] rows)
        => Assert.Equal(rows, Assert.IsAssignableFrom<CalendarKindConfig>(config).ShownSettings);

    [Fact]
    public void S3641_each_kind_reads_only_its_own_lengths()
    {
        var month = new CalendarWidgetConfig();
        Assert.Equal(new CalendarPeriod(month.EffectiveWeekStart), month.Period);

        // [S-17685] The week is always its seven days.
        var week = new CalendarWeekConfig { WeekFrom = WeekFirstDay.Today };
        Assert.Equal(CalendarPeriod.WeekDefaultDays, week.Period.Days);
        Assert.Equal(7, week.Period.Days);
        Assert.Equal(WeekFirstDay.Today, week.Period.WeekFrom);
        Assert.Equal(CalendarPeriod.AgendaDefaultDays, week.Period.AgendaLength);

        var agenda = new CalendarAgendaConfig { AgendaDays = 2 };
        Assert.Equal(2, agenda.Period.AgendaLength);
        Assert.Equal(CalendarPeriod.WeekDefaultDays, agenda.Period.Days);
    }
}
