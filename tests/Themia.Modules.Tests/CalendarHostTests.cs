using System.Text.Json.Nodes;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Storage;
using Themia.Sdk;
using Themia.Widget.Calendar;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-3636] [S-3637] The agenda's range and the week's first column, alone and through the state file.</summary>
public sealed class CalendarHostTests
{
    private static readonly WidgetId Agenda = new("calendarAgenda");
    private static readonly WidgetId Week = new("calendarWeek");
    private static readonly WidgetId Strip = new("calendarStrip");

    [Fact]
    public void S3636_the_agenda_config_carries_its_range_and_offers_the_named_ones()
    {
        var agenda = new CalendarAgendaConfig();
        Assert.Equal(30, agenda.AgendaDays);
        Assert.Equal(30, agenda.Period.AgendaLength);
        Assert.Equal([1, 2, 3, 7, 14, 30, 90, 180, 365], CalendarPeriod.AgendaDayPresets);

        agenda.AgendaDays = 12;
        Assert.Equal(12, agenda.Period.AgendaLength);
        Assert.Equal(12, ((CalendarAgendaConfig)agenda.Clone()).AgendaDays);
    }

    // ---- [S-3636] / [S-3637] through the state file ------------------------------------------------

    private static JsonNode StateWith(WidgetId kind, string configJson)
    {
        var state = AppState.CreateDefault();
        state.Views[0].Add(WidgetInstance.Create(kind, new FracRect(0.1, 0.1, 0.2, 0.2)));
        var document = JsonNode.Parse(SettingsTransfer.Serialize(state))!;
        var widget = document["views"]![0]!["widgets"]!.AsArray().First(w => w!["config"]!["kind"]!.GetValue<string>() == kind.Value)!;
        widget["config"] = JsonNode.Parse(configJson);
        return document;
    }

    private static T ConfigOf<T>(ParseResult parsed, WidgetId kind)
        where T : WidgetConfig
        => Assert.IsType<T>(parsed.State!.Views[0].Widgets.First(w => w.Kind == kind).Config);

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(900, 365)]
    public void S3636_an_agenda_range_out_of_bounds_is_repaired_and_said(int stored, int repaired)
    {
        var parsed = StateDocument.Parse(StateWith(Agenda, $$"""{"kind":"calendarAgenda","agendaDays":{{stored}}}""").ToJsonString());

        Assert.Equal(ParseRefusal.None, parsed.Refusal);
        Assert.Equal(repaired, ConfigOf<CalendarAgendaConfig>(parsed, Agenda).AgendaDays);
        Assert.Contains(parsed.Repairs, r => r.Contains("agenda days", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{"kind":"calendarWeek","weekFrom":"today"}""", WeekFirstDay.Today)]
    [InlineData("""{"kind":"calendarWeek","weekFrom":"tomorrow"}""", WeekFirstDay.Week)]
    [InlineData("""{"kind":"calendarWeek","weekFrom":7}""", WeekFirstDay.Week)]
    public void S3637_a_week_first_day_out_of_bounds_falls_back(string json, WeekFirstDay from)
    {
        var parsed = StateDocument.Parse(StateWith(Week, json).ToJsonString());

        Assert.Equal(ParseRefusal.None, parsed.Refusal);
        Assert.Equal(from, ConfigOf<CalendarWeekConfig>(parsed, Week).WeekFrom);
    }

    [Fact]
    public void S22910_S22921_a_saved_week_has_names_and_a_day_saved_as_a_list_is_its_bar()
    {
        var parsed = StateDocument.Parse(StateWith(Week, """{"kind":"calendarWeek","weekFrom":"today"}""").ToJsonString());
        Assert.Equal((WeekStyle.Hours, WeekFirstDay.Today), (ConfigOf<CalendarWeekConfig>(parsed, Week).Style, ConfigOf<CalendarWeekConfig>(parsed, Week).WeekFrom));

        var blocks = StateDocument.Parse(StateWith(Week, """{"kind":"calendarWeek","style":"blocks","fromHour":6,"toHour":20}""").ToJsonString());
        Assert.Equal((WeekStyle.Blocks, new DayHours(6, 20)), (ConfigOf<CalendarWeekConfig>(blocks, Week).Style, ConfigOf<CalendarWeekConfig>(blocks, Week).Hours));

        // [S-22925] Hours that are no part of a day are the default ones, said in the log.
        var wrong = StateDocument.Parse(StateWith(Week, """{"kind":"calendarWeek","fromHour":20,"toHour":6,"days":["sat","mon","someday"]}""").ToJsonString());
        Assert.Equal(DayHours.Default, ConfigOf<CalendarWeekConfig>(wrong, Week).Hours);
        Assert.Contains(wrong.Repairs, r => r.Contains("week hours", StringComparison.Ordinal));
        Assert.Equal(["mon", "sat"], ConfigOf<CalendarWeekConfig>(wrong, Week).Days!);
        Assert.Contains(wrong.Repairs, r => r.Contains("week days", StringComparison.Ordinal));

        // A look the day no longer has is its first one, said in the log.
        var kind = new WidgetId("calendarDay");
        var day = StateDocument.Parse(StateWith(kind, """{"kind":"calendarDay","style":"list","showBirthdays":false}""").ToJsonString());
        Assert.Equal(ParseRefusal.None, day.Refusal);
        Assert.False(ConfigOf<CalendarDayConfig>(day, kind).ShowBirthdays);
        Assert.Equal(DayStyle.Bar, ConfigOf<CalendarDayConfig>(day, kind).Style);
        Assert.Contains(day.Repairs, r => r.Contains("style unknown", StringComparison.Ordinal));
    }

    [Fact]
    public void S19200_the_week_strip_round_trips_through_json()
    {
        var json = System.Text.Json.JsonSerializer.Serialize<WidgetConfig>(new CalendarStripConfig { WeekFrom = WeekFirstDay.Today }, StateJson.WidgetConfig);
        var back = Assert.IsType<CalendarStripConfig>(System.Text.Json.JsonSerializer.Deserialize(json, StateJson.WidgetConfig));
        Assert.Equal((new WidgetId("calendarStrip"), WeekFirstDay.Today), (back.Kind, back.WeekFrom));
        Assert.Empty(back.Repair());
    }

    [Fact]
    public void S14502_a_stored_count_the_card_now_holds_is_dropped_loudly()
    {
        // [S-14502] How many days, hours or lines a calendar shows is its card's: a file that still stores one loads with the
        // key dropped, said in the log (StateDocument.DropUnknownKeys).
        var parsed = StateDocument.Parse(StateWith(Week, """{"kind":"calendarWeek","weekDays":5,"dayHours":8,"monthLines":3,"weekHours":8}""").ToJsonString());

        Assert.Equal(ParseRefusal.None, parsed.Refusal);
        foreach (var key in new[] { "weekDays", "dayHours", "monthLines", "weekHours" })
        {
            Assert.Contains(parsed.Repairs, r => r.Contains($"unknown config key '{key}'", StringComparison.Ordinal));
        }

        // [S-20045] Nor how many rows a calendar's list shows.
        foreach (var (kind, key) in new[] { ("calendarStrip", "weekRows"), ("calendarDay", "rows"), ("calendarAgenda", "rows") })
        {
            var stored = StateDocument.Parse(StateWith(new WidgetId(kind), $$"""{"kind":"{{kind}}","{{key}}":4}""").ToJsonString());
            Assert.Equal(ParseRefusal.None, stored.Refusal);
            Assert.Contains(stored.Repairs, r => r.Contains($"unknown config key '{key}'", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void S3637_the_week_and_agenda_settings_round_trip()
    {
        var state = AppState.CreateDefault();
        var week = WidgetInstance.Create(Strip, new FracRect(0.1, 0.1, 0.2, 0.2));
        week.Id = "week";
        week.Config = new CalendarStripConfig { WeekFrom = WeekFirstDay.Today };
        var agenda = WidgetInstance.Create(Agenda, new FracRect(0.4, 0.1, 0.2, 0.2));
        agenda.Id = "agenda";
        agenda.Config = new CalendarAgendaConfig { AgendaDays = 2 };
        state.Views[0].Add(week);
        state.Views[0].Add(agenda);

        var parsed = StateDocument.Parse(SettingsTransfer.Serialize(state));
        T Of<T>(string id) => Assert.IsType<T>(parsed.State!.Views[0].Widgets.First(w => w.Id == id).Config);

        var w = Of<CalendarStripConfig>("week");
        Assert.Equal(WeekFirstDay.Today, w.WeekFrom);
        Assert.Equal(new CalendarPeriod(w.EffectiveWeekStart, CalendarPeriod.WeekDefaultDays, WeekFirstDay.Today), w.Period);
        Assert.Equal(2, Of<CalendarAgendaConfig>("agenda").AgendaDays);
        Assert.Equal(new CalendarPeriod(w.EffectiveWeekStart, AgendaDays: 2), Of<CalendarAgendaConfig>("agenda").Period);
        Assert.DoesNotContain(parsed.Repairs, r => r.Contains("calendar", StringComparison.Ordinal) || r.Contains("agenda", StringComparison.Ordinal));
    }
}
