using Themia.Core.Model;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

public class UsedColoursTests
{
    private static AppState State(params ViewWidget[] widgets)
    {
        var state = AppState.CreateDefault();
        var view = state.Views[0];
        view.RemoveAll(_ => true);
        foreach (var widget in widgets)
        {
            view.Add(WidgetOf(widget));
        }

        return state;
    }

    private static WidgetInstance WidgetOf(ViewWidget widget) => new(widget) { W = 100, H = 100 };

    private static ViewWidget Widget(string id, string? card = null, string? items = null, string? text = null) => new()
    {
        Id = id,
        Config = new DeskIconFake { Item = id },
        Background = card is null ? new() : FillChoice.Of(card, 1),
        ItemBackground = items is null ? new() : FillChoice.Of(items, 0.5),
        ItemTextColours = ColourPair.Of(text),
    };

    [Fact]
    public void S24848_the_colours_set_for_the_same_come_first_then_the_others_each_once_and_the_most_used_first()
    {
        var state = State(
            Widget("a", card: "#111111", text: "#AAAAAA"),
            Widget("b", card: "#222222", items: "#BBBBBB"),
            Widget("c", card: "#222222", items: "#111111", text: "#BBBBBB"));

        Assert.Equal(["#222222", "#111111", "#BBBBBB", "#AAAAAA"], UsedColours.Of(state, ColourUse.Card, dark: false, []));
        Assert.Equal(["#BBBBBB", "#111111"], UsedColours.Of(state, ColourUse.Item, dark: false, []).Take(2));
    }

    [Fact]
    public void S24848_a_pick_on_a_widget_moves_no_dot()
    {
        var widget = Widget("a", card: "#111111", text: "#AAAAAA");
        var state = State(widget, Widget("b", card: "#222222"));
        var before = UsedColours.Of(state, ColourUse.Card, dark: false, ["a"]);
        Assert.Equal(["#222222", "#AAAAAA"], before);

        state.Views[0].Widgets.First(w => w.Id == "a").Background = FillChoice.Of("#222222", 1);
        Assert.Equal(before, UsedColours.Of(state, ColourUse.Card, dark: false, ["a"]));
    }

    [Fact]
    public void S24848_the_apps_own_colour_is_offered_for_everything_but_what_it_is_the_default_of()
    {
        var state = State();
        state.Design.AccentColours = ColourPair.Of("#123456");
        state.Views[0].Color = "#654321";

        Assert.DoesNotContain("#123456", UsedColours.Of(state, ColourUse.Accent, dark: false, []));
        Assert.Contains("#123456", UsedColours.Of(state, ColourUse.Card, dark: false, []));
        Assert.Equal("#654321", UsedColours.Of(state, ColourUse.View, dark: false, [])[0]);
    }

    [Fact]
    public void S24848_the_dots_are_those_in_use_filled_up_from_the_table()
    {
        var table = ColorPresets.CardDots;
        Assert.Equal(["#111111", "#0078D4", .. table.Select(p => p.Hex).Where(h => h != "#0078D4").Take(4)],
            ColorPresets.Dots(ColorPresets.Surfaces, string.Empty, ["#111111", "#0078D4"]).Select(d => d.Hex));

        string[] many = ["#000001", "#000002", "#000003", "#000004", "#000005", "#000006", "#000007"];
        Assert.Equal(many.Take(6), ColorPresets.Dots(ColorPresets.Surfaces, "#000002", many).Select(d => d.Hex));
        Assert.Equal(["#000007", .. many.Take(6)], ColorPresets.Dots(ColorPresets.Surfaces, "#000007", many).Select(d => d.Hex));
    }
}
