using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Facts;
using Themia.Tests;
using Xunit;

namespace Themia.Widget.CpuFacts.Tests;

/// <summary>[S-21975] The processor's nine facts as cards: what each says, in every box and state, in the app's own words.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class CpuCardsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 16, 30, 0, TimeSpan.Zero);

    private static readonly CpuFigures Figures = new()
    {
        Name = "AMD Ryzen 9 7950X 16-Core Processor", Load = 0.34, Mhz = 4870, BaseMhz = 4500, Cores = 16, Logical = 32, Processes = 312, Threads = 4870, Handles = 148_320,
        Uptime = new TimeSpan(3, 4, 12, 0), Temperature = new CpuTemperature(62, CpuTemperatureSource.CoreTemp),
    };

    private static readonly IReadOnlyList<FactProgram> Programs =
    [
        new("Desktop Window Manager", "Desktop", null, new ProcessSample("dwm.exe", 0.12, 0)),
        new("Blender", null, null, new ProcessSample("blender.exe", 0.08, 0)),
        new("Explorer", null, null, new ProcessSample("explorer.exe", 0.01, 0)),
    ];

    public static TheoryData<string> Keys() => ["temperature", "speed", "uptime", "baseSpeed", "cores", "logical", "processes", "threads", "handles"];

    private static MeterSpan Load()
    {
        var track = new MeterSpanTrack(MeterTiming.MaxSpanSeconds, 1);
        track.Take([.. Enumerable.Range(0, 3600).Select(i => 0.3 + (0.2 * Math.Sin(i / 200.0)))], 3600);
        return track.Read();
    }

    private static CpuRead Read(CpuFigures figures, bool all = true) => new(figures, Now, all ? Load() : null, all ? Programs : []);

    [Theory]
    [MemberData(nameof(Keys))]
    public void S21975_every_fact_holds_in_every_box_and_state(string key)
    {
        CpuRead[] states =
        [
            Read(Figures),
            Read(Figures, all: false),
            Read(new CpuFigures()),
            Read(Figures with { Load = 1, Mhz = 1200, Temperature = new CpuTemperature(104, CpuTemperatureSource.HwInfo), Uptime = new TimeSpan(214, 23, 59, 0), Processes = 1999, Threads = 48_700, Handles = 1_148_320 }),
            Read(Figures with { Load = null, BaseMhz = null, Cores = null, Logical = null, Name = null, Uptime = TimeSpan.FromMinutes(4) }),
        ];
        Assert.All(states, read => FactPlans.Hold(CpuCards.Of(key, read)));
    }

    [Theory]
    [InlineData("temperature")]
    [InlineData("speed")]
    [InlineData("processes")]
    public void S21975_a_card_keeps_its_parts_while_the_load_and_the_heat_move(string key)
        => FactPlans.Same(
            CpuCards.Of(key, Read(Figures with { Load = 0.04, Temperature = new CpuTemperature(52, CpuTemperatureSource.CoreTemp) })),
            CpuCards.Of(key, Read(Figures with { Load = 1, Temperature = new CpuTemperature(70, CpuTemperatureSource.CoreTemp) })),
            text => System.Text.RegularExpressions.Regex.Replace(text, "[0-9]+", "#"));

    [Fact]
    public void S21975_the_up_time_keeps_its_parts_from_one_restart_to_another()
        => FactPlans.Same(
            CpuCards.Of("uptime", Read(Figures with { Uptime = new TimeSpan(2, 5, 0, 0) })),
            CpuCards.Of("uptime", Read(Figures with { Uptime = new TimeSpan(4, 13, 0, 0) })),
            text => System.Text.RegularExpressions.Regex.Replace(text, "[0-9]+|Mon|Tue|Wed|Thu|Fri|Sat|Sun|AM|PM", "#"));

    [Theory]
    [MemberData(nameof(Keys))]
    public void S21975_the_natural_card_names_its_fact_and_says_its_figure(string key)
    {
        var card = CpuCards.Of(key, Read(Figures));
        var (width, height) = FactCardPlan.Natural(card.Class);
        var texts = FactPlans.Texts(FactPlans.Of(card, width, height));
        Assert.Contains(texts, t => card.Names.Contains(t));
        Assert.Contains(card.Figures[0].Text, texts);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void S21975_what_windows_does_not_say_is_a_dash_and_why(string key)
    {
        var card = CpuCards.Of(key, Read(new CpuFigures()));
        Assert.Equal(FactCard.None, card.Figures[0].Text);
        Assert.Equal("Not reported", card.Off![0].Ways[0]);
    }

    [Fact]
    public void S21975_the_levels_are_the_table_s()
    {
        FactCard At(double celsius) => CpuCards.Of("temperature", Read(Figures with { Temperature = new CpuTemperature(celsius, CpuTemperatureSource.CoreTemp) }));
        Assert.Equal(["Normal", "Warm", "Hot"], new[] { 62d, 88, 97 }.Select(c => At(c).Level!.Word));
        Assert.Null(CpuCards.Of("speed", Read(Figures with { BaseMhz = null })).Level);
    }

    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21975_figures_are_worded_by_the_app_s_formatters(Locale locale)
    {
        try
        {
            Strings.SetLocale(locale);
            string Figure(string key) => CpuCards.Of(key, Read(Figures)).Figures[0].Text;
            Assert.Equal(CpuDetailRules.Celsius(locale, 62), Figure("temperature"));
            Assert.Equal(CpuDetailRules.Gigahertz(locale, 4870), Figure("speed"));
            Assert.Equal(Formatting.Duration(locale, Figures.Uptime!.Value, 2), Figure("uptime"));
            Assert.Equal(LocaleFormat.Integer(locale, 148_320), Figure("handles"));
            var temperature = CpuCards.Of("temperature", Read(Figures));
            Assert.Contains(temperature.Rows, r => r.Row.Values.Any(v => v.Text == Formatting.Percent(locale, 0.34)));
            Assert.Contains(Formatting.Percent(locale, 0.12), temperature.Causes!.Rows[0].Row.Values[0].Text, StringComparison.Ordinal);
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }

    [Fact]
    public void S21975_the_restart_is_a_weekday_within_the_week_and_a_date_before_it()
    {
        string Note(TimeSpan up) => CpuCards.Of("uptime", Read(Figures with { Uptime = up })).Context[0].Ways[2];
        var recent = (Now - TimeSpan.FromDays(3)).ToLocalTime().DateTime;
        var old = (Now - TimeSpan.FromDays(23)).ToLocalTime().DateTime;
        Assert.Contains(LocaleFormat.WeekdayName(Locale.En, recent.DayOfWeek, NameWidth.Short), Note(TimeSpan.FromDays(3)), StringComparison.Ordinal);
        Assert.Equal("since " + LocaleFormat.Date(Locale.En, old, DateStyle.MonthDayShort), Note(TimeSpan.FromDays(23)));
    }

    /// <summary>[S-21975] A moment on the card always says what it is of, and a rail that would be empty or full is none.</summary>
    [Fact]
    public void S21975_a_restart_is_never_a_bare_moment_and_its_rail_only_within_the_week()
    {
        foreach (var up in new[] { new TimeSpan(3, 4, 12, 0), TimeSpan.FromDays(23) })
        {
            var card = CpuCards.Of("uptime", Read(Figures with { Uptime = up }));
            var bare = card.Context[0].Ways[2]["since ".Length..];
            Assert.All(FactPlans.Sizes, box => Assert.DoesNotContain(bare, FactPlans.Texts(FactPlans.Of(card, box.Width, box.Height))));
        }

        FactPicture? Rail(TimeSpan up) => CpuCards.Of("uptime", Read(Figures with { Uptime = up })).Picture;
        Assert.Null(Rail(TimeSpan.FromMinutes(4)));
        Assert.NotNull(Rail(TimeSpan.FromDays(3)));
        Assert.Null(Rail(TimeSpan.FromDays(7)));
    }

    [Fact]
    public void S21975_the_up_time_has_two_units_from_an_hour_and_no_seconds_under_it()
    {
        string Figure(TimeSpan up) => CpuCards.Of("uptime", Read(Figures with { Uptime = up })).Figures[0].Text;
        Assert.Equal("3d 0h", Figure(new TimeSpan(3, 0, 12, 0)));
        Assert.Equal("2h 5m", Figure(new TimeSpan(2, 5, 0)));
        Assert.Equal("12m", Figure(new TimeSpan(0, 12, 5)));
    }

    /// <summary>[S-21975] A count without its reason is only a number: from 160x60 on, and on the small tile, each says one more thing.</summary>
    [Theory]
    [InlineData("baseSpeed")]
    [InlineData("processes")]
    [InlineData("threads")]
    [InlineData("handles")]
    public void S21975_a_count_says_what_it_belongs_to_on_a_small_card(string key)
    {
        var card = CpuCards.Of(key, Read(Figures));
        if (key != "handles")
        {
            // Six digits leave no phrase its room beside them.
            Assert.Contains(FactPlans.Of(card, 160, 60).Parts, p => p.Spot == FactSpot.Context);
        }

        Assert.Contains(FactPlans.Of(card, 110, 100).Parts, p => p.Spot == FactSpot.Context);
    }

    [Fact]
    public void S21975_a_thousandth_process_does_not_turn_the_card()
        => FactPlans.Same(
            CpuCards.Of("processes", Read(Figures with { Processes = 999 })),
            CpuCards.Of("processes", Read(Figures with { Processes = 1000 })),
            text => System.Text.RegularExpressions.Regex.Replace(text, "[0-9,]+", "#"));

    /// <summary>[S-21975] Every name is a whole word: a card too narrow for it has the figure alone.</summary>
    [Fact]
    public void S21975_no_name_is_a_stub()
    {
        foreach (var key in Keys())
        {
            var card = CpuCards.Of(key, Read(Figures));
            Assert.All(card.Names.Concat(card.Tags), n => Assert.False(n.EndsWith('.'), n));
        }
    }
}
