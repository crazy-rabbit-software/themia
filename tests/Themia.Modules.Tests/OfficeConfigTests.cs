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

        var agenda = StateDocument.Parse(StateWith(new WidgetId("calendar"), """{"kind":"calendar","style":"agenda","agendaCount":900}""").ToJsonString());
        Assert.Equal(ParseRefusal.None, agenda.Refusal);
        var a = ConfigOf<CalendarWidgetConfig>(agenda, new WidgetId("calendar"));
        Assert.Equal(100, a.AgendaCount);
        Assert.Equal(CalendarStyle.Agenda, a.Style);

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
        var widget = WidgetInstance.Create(new WidgetId("calendar"), new FracRect(0.1, 0.1, 0.2, 0.2));
        widget.Id = "year";
        widget.Config = new CalendarWidgetConfig
        {
            Style = CalendarStyle.Year,
            AccountIds = ["google:1"],
            Calendars = new() { ["google:1"] = ["work@group.calendar.google.com"] },
            CalendarColors = new() { ["work@group.calendar.google.com"] = "#ff9660" },
            ShowBirthdays = false,
        };
        state.Views[0].Widgets.Add(widget);
        var agenda = WidgetInstance.Create(new WidgetId("calendar"), new FracRect(0.4, 0.1, 0.2, 0.2));
        agenda.Id = "agenda";
        agenda.Config = new CalendarWidgetConfig { Style = CalendarStyle.Agenda, AgendaCount = 7 };
        state.Views[0].Widgets.Add(agenda);

        var json = SettingsTransfer.Serialize(state);

        var parsed = StateDocument.Parse(json);
        CalendarWidgetConfig Of(string id) => Assert.IsType<CalendarWidgetConfig>(parsed.State!.Views[0].Widgets.First(w => w.Id == id).Config);
        var back = Of("year");
        Assert.Equal(["google:1"], back.AccountIds);
        Assert.Equal(["work@group.calendar.google.com"], back.Calendars["google:1"]);
        Assert.Equal("#ff9660", back.CalendarColors["work@group.calendar.google.com"]);
        Assert.Equal(CalendarStyle.Year, back.Layout);
        Assert.False(back.ShowBirthdays);
        Assert.Equal(7, Of("agenda").AgendaCount);
        Assert.Equal(CalendarStyle.Agenda, Of("agenda").Style);
        Assert.DoesNotContain(parsed.Repairs, r => r.Contains("calendar", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(CalendarStyle.Month, "month")]
    [InlineData(CalendarStyle.Week, "week")]
    [InlineData(CalendarStyle.Day, "day")]
    [InlineData(CalendarStyle.Year, "year")]
    [InlineData(CalendarStyle.Agenda, "agenda")]
    public void S3640_one_calendar_kind_stores_its_layout_as_its_style(CalendarStyle style, string wire)
    {
        var config = Assert.IsType<CalendarWidgetConfig>(WidgetConfig.CreateDefault(new WidgetId("calendar")));
        Assert.Equal(CalendarStyle.Month, config.Style);
        config.Style = style;
        Assert.Equal(style, config.Layout);

        var copy = Assert.IsType<CalendarWidgetConfig>(config.Clone());
        Assert.Equal(style, copy.Style);

        var json = System.Text.Json.JsonSerializer.Serialize<WidgetConfig>(config, StateJson.WidgetConfig);
        using (var document = System.Text.Json.JsonDocument.Parse(json))
        {
            Assert.Equal("calendar", document.RootElement.GetProperty("kind").GetString());
            Assert.Equal(wire, document.RootElement.GetProperty("style").GetString());
            Assert.False(document.RootElement.TryGetProperty("layout", out _));
        }

        var back = Assert.IsType<CalendarWidgetConfig>(System.Text.Json.JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal(style, back.Style);
        Assert.Empty(back.Repair());
    }

    [Fact]
    public void S3640_the_styles_are_listed_month_week_day_year_agenda()
        => Assert.Equal(["month", "week", "day", "year", "agenda"], Themia.Core.Widgets.WidgetStyles.For(new WidgetId("calendar")).Select(s => s.Name));

    [Fact]
    public void S3640_an_unknown_calendar_style_is_repaired_to_the_month()
    {
        var parsed = StateDocument.Parse(StateWith(new WidgetId("calendar"), """{"kind":"calendar","style":"fortnight"}""").ToJsonString());

        Assert.Equal(ParseRefusal.None, parsed.Refusal);
        Assert.Equal(CalendarStyle.Month, ConfigOf<CalendarWidgetConfig>(parsed, new WidgetId("calendar")).Style);
        Assert.Contains(parsed.Repairs, r => r.Contains("calendar style unknown", StringComparison.Ordinal));
    }

    [Fact]
    public void S3641_the_calendar_stores_the_union_of_what_its_styles_use()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(WidgetInstance.Create(new WidgetId("calendar"), new FracRect(0.1, 0.1, 0.2, 0.2)).Config, StateJson.WidgetConfig);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        string[] names = [.. document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)];

        // [S-3770] No calendar stores a week start: it is the shared regional setting.
        Assert.Equal(
            [.. new[] { "kind", "style", "accountIds", "calendars", "calendarColors", "showBirthdays", "weekFrom", "agendaCount", "agendaDays", "rows", "lines", "yearNumbers", "monthEvents", "weekRows", "weekTitles" }.Order(StringComparer.Ordinal)],
            names);
    }

    public static TheoryData<CalendarStyle, CalendarSetting[]> StyleSettings() => new()
    {
        { CalendarStyle.Month, [CalendarSetting.MonthEvents] },
        { CalendarStyle.Day, [] },
        { CalendarStyle.Year, [CalendarSetting.YearNumbers] },
        { CalendarStyle.Week, [CalendarSetting.WeekFrom, CalendarSetting.WeekTitles, CalendarSetting.WeekRows] },
        { CalendarStyle.Agenda, [CalendarSetting.AgendaRange, CalendarSetting.AgendaCount, CalendarSetting.AgendaRows] },
    };

    [Theory]
    [MemberData(nameof(StyleSettings))]
    public void S3641_each_style_shows_only_its_own_settings(CalendarStyle style, CalendarSetting[] rows)
        => Assert.Equal(rows, new CalendarWidgetConfig { Style = style }.ShownSettings);

    [Fact]
    public void S3641_a_style_reads_only_its_own_lengths()
    {
        var config = new CalendarWidgetConfig { WeekFrom = WeekFirstDay.Today, AgendaDays = 2 };

        config.Style = CalendarStyle.Month;
        Assert.Equal(new Themia.Core.Office.CalendarPeriod(config.EffectiveWeekStart), config.Period);

        // [S-14502] A week's days are its card's: the period read covers the most it may show.
        config.Style = CalendarStyle.Week;
        Assert.Equal(CalendarPeriod.WeekMaxDays, config.Period.Days);
        Assert.Equal(WeekFirstDay.Today, config.Period.WeekFrom);
        Assert.Equal(CalendarPeriod.AgendaDefaultDays, config.Period.AgendaLength);

        config.Style = CalendarStyle.Agenda;
        Assert.Equal(2, config.Period.AgendaLength);
        Assert.Equal(CalendarPeriod.WeekDefaultDays, config.Period.Days);
    }
}
