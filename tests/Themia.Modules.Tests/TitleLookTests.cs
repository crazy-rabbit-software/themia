using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-25025]..[S-25028] A title bar's own font, colour and resting buttons.</summary>
public sealed class TitleLookTests
{
    private static WidgetInstance Of(string kind) => WidgetInstance.Create(new WidgetId(kind), new FracRect(0, 0, 0.1, 0.1));

    private static (AppState State, ViewState View, WidgetSelection Selection) Selected(params string[] kinds)
    {
        var view = ViewState.Create("v");
        for (var i = 0; i < kinds.Length; i++)
        {
            var widget = Of(kinds[i]);
            widget.Id = $"w{i}";
            view.Add(widget);
        }

        var selection = new WidgetSelection();
        selection.Replace(view.Id, [.. view.Widgets.Select(w => w.Id)]);
        return (new AppState { Views = [view] }, view, selection);
    }

    [Fact]
    public void S25028_the_title_is_offered_while_the_bar_stands_and_its_buttons_where_there_are_some()
    {
        var (state, view, selection) = Selected("fence", "clock", "cpu");
        IReadOnlyList<AppearanceLine> Lines(params string[] ids)
        {
            selection.Replace(view.Id, ids);
            return SelectionPage.AppearanceLines(QuickSet.For(state, selection, view.Id));
        }

        Assert.Equal([AppearanceLine.TitleFont, AppearanceLine.TitleColour, AppearanceLine.TitleButtons], Lines("w0").Where(Titles));
        Assert.DoesNotContain(Lines("w1"), Titles);
        Assert.Equal([AppearanceLine.TitleFont, AppearanceLine.TitleColour], Lines("w2").Where(Titles));

        // One that rolls up has its chevron.
        ((IHeaded)view.Widgets[2].Config).Head.RollUp = true;
        Assert.Contains(AppearanceLine.TitleButtons, Lines("w2"));

        ((IHeaded)view.Widgets[0].Config).Head.Place = HeadPlace.Hidden;
        Assert.DoesNotContain(Lines("w0"), Titles);

        static bool Titles(AppearanceLine line) => line is AppearanceLine.TitleFont or AppearanceLine.TitleColour or AppearanceLine.TitleButtons;
    }

    [Fact]
    public void S25028_every_kind_with_buttons_has_a_title_bar()
        => Assert.All(ModuleCatalog.Widgets.Where(d => d.Traits.HasFlag(WidgetTraits.TitleButtons)), d => Assert.True(TitleLook.Has(Of(d.Id.Value)), d.Id.Value));

    [Fact]
    public void S25028_a_countdown_has_no_buttons_to_show_on_hover()
        => Assert.False(TitleLook.HasButtons(Of("countdown")));

    [Fact]
    public void S25025_several_that_differ_read_mixed_and_take_one_together()
    {
        var (state, view, selection) = Selected("fence", "tasks", "clock");
        view.Widgets[0].TitleFont = "Georgia";
        var offer = QuickSet.For(state, selection, view.Id);
        Assert.Null(offer.TitleFont);
        Assert.Null(SelectionPage.TitleFont(offer, _ => { }).Current);

        Assert.Equal(2, QuickSet.SetTitleFont(view, ["w0", "w1", "w2"], "Arial"));
        Assert.Equal(2, QuickSet.SetTitleColour(view, ["w0", "w1", "w2"], ColourPair.Of("#107C10")));
        Assert.Equal(2, QuickSet.SetTitleButtonsOnHover(view, ["w0", "w1", "w2"], onHover: true));
        offer = QuickSet.For(state, selection, view.Id);
        Assert.Equal(("Arial", "#107C10", true), (offer.TitleFont, offer.TitleColours!.Dark, offer.TitleButtonsOnHover));
        Assert.Equal(string.Empty, view.Widgets[2].TitleFont);
    }

    [Fact]
    public void S25025_as_it_comes_it_is_not_in_the_file_and_what_is_wrong_in_it_is_repaired()
    {
        var plain = Of("fence").Widget;
        var stored = JsonSerializer.Serialize(plain, StateJson.Options);
        Assert.All(new[] { "titleFont", "titleColours", "titleButtonsOnHover" }, field => Assert.DoesNotContain(field, stored, StringComparison.Ordinal));

        plain.TitleFont = "Comic Sans MS";
        plain.TitleColours = ColourPair.Of("#107C10");
        plain.TitleButtonsOnHover = true;
        var back = JsonSerializer.Deserialize<ViewWidget>(JsonSerializer.Serialize(plain, StateJson.Options), StateJson.Options)!;
        Assert.True(back.SameLook(plain));

        back.TitleFont = "ms-appx:///evil.ttf#x";
        var widget = new WidgetInstance(back);
        Assert.Contains(widget.Repair(), r => r.Contains("title font", StringComparison.Ordinal));
        Assert.Equal(string.Empty, widget.TitleFont);
    }

    /// <summary>[S-25026] Moved to where it reads on the card; as picked where nothing says what is under it.</summary>
    [Theory]
    [InlineData("#1B2A6B", true)]
    [InlineData("#FFF100", false)]
    public void S25026_a_title_reads_on_its_card(string picked, bool dark)
    {
        var ground = dark ? new RgbColor(0x20, 0x20, 0x20) : new RgbColor(0xFB, 0xFB, 0xFB);
        var words = CardColours.Words(ColourPair.Of(picked), dark, ground)!.Value;
        Assert.True(ReadableColour.Contrast(words, ground) >= 4.5);
        var bare = CardColours.Words(ColourPair.Of(picked), dark, null)!.Value;
        Assert.Equal(picked, HexColor.From(bare.R, bare.G, bare.B));
        Assert.Null(CardColours.Words(ColourPair.None, dark, ground));
    }
}
