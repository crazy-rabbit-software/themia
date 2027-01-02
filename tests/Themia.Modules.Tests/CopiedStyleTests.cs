using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24990]..[S-24993] What a widget's style is, and how it goes onto another.</summary>
public sealed class CopiedStyleTests
{
    private static WidgetInstance New(string kind) => WidgetInstance.Create(new WidgetId(kind), new FracRect(0.1, 0.2, 0.3, 0.4));

    private static WidgetInstance Dressed(string kind)
    {
        var widget = New(kind);
        widget.Background = FillChoice.Of("#102030", 0.5);
        widget.BackgroundImage = @"C:\walls\lake.png";
        widget.BackgroundImageOpacity = 0.4;
        widget.ItemBackground = FillChoice.Of("#405060", 0.7);
        widget.ItemTextColours = ColourPair.Of("#708090");
        widget.IconTint = FillChoice.Of("#CA5010", 0.6);
        widget.NeverFades = true;
        widget.TitleFont = "Georgia";
        widget.TitleColours = ColourPair.Of("#8764B8");
        widget.TitleButtonsOnHover = true;
        widget.Scale = 1.5;
        foreach (var slot in ModuleCatalog.Of(widget.Kind).Colours(widget.Config))
        {
            widget.Colours = widget.Colours.With(slot.Role, ColourPair.Of("#A0B0C0"));
        }

        if (widget.Config is IHeaded headed)
        {
            headed.Head.Place = HeadPlace.Bottom;
            headed.Head.Icon = "x";
            headed.Head.RollUp = true;
            headed.OwnTitle = "Mine";
        }

        return widget;
    }

    private static string Json(WidgetConfig config) => JsonSerializer.Serialize(config, StateJson.WidgetConfig);

    /// <summary>A field of the look nobody decided about would stay behind unsaid when a style is copied.</summary>
    [Fact]
    public void S24992_every_stored_field_of_the_look_the_head_and_a_fence_is_style_or_said_not_to_be()
    {
        var style = CopiedStyle.Parts.SelectMany(p => p.Fields).ToList();
        Assert.Equal(style.Count, style.Distinct(StringComparer.Ordinal).Count());
        Assert.Empty(style.Intersect(CopiedStyle.NotStyle.Keys, StringComparer.Ordinal));

        List<string> stored = [.. Fields(typeof(ViewWidget)), .. Fields(typeof(HeadConfig)), .. Fields(WidgetConfig.CreateDefault(new WidgetId("fence")).GetType())];
        List<string> decided = [.. style, .. CopiedStyle.NotStyle.Keys];
        Assert.True(!stored.Except(decided).Any(), $"decide in CopiedStyle whether it is style: {string.Join(", ", stored.Except(decided))}");
        Assert.True(!decided.Except(stored).Any(), $"no such field any more: {string.Join(", ", decided.Except(stored))}");

        static IEnumerable<string> Fields(Type type)
            => StateJson.Options.GetTypeInfo(type).Properties.Where(p => p.Get is not null).Select(p => $"{type.Name}.{p.Name}");
    }

    [Fact]
    public void S24990_the_whole_look_goes_to_another_widget_of_the_kind_and_its_content_size_and_place_stay()
    {
        var from = Dressed("cpu");
        var to = New("cpu");
        ((IHeaded)to.Config).OwnTitle = "Theirs";
        var (id, rect) = (to.Id, to.Rect);

        Assert.True(CopiedStyle.Changes(from, to));
        Assert.False(to.Background.SameAs(from.Background), "asking changes nothing");
        Assert.True(CopiedStyle.Apply(from, to));

        Assert.True(to.Background.SameAs(from.Background));
        Assert.Equal((from.BackgroundImage, from.BackgroundImageOpacity), (to.BackgroundImage, to.BackgroundImageOpacity));
        Assert.True(from.Colours.IsSet);
        Assert.True(to.Colours.SameAs(from.Colours));
        Assert.Equal(1.5, to.Scale);
        var head = ((IHeaded)to.Config).Head;
        Assert.Equal((HeadPlace.Bottom, string.Empty, false), (head.Place, head.Icon, head.RollUp));
        Assert.Equal("Theirs", ((IHeaded)to.Config).OwnTitle);
        Assert.Equal((id, rect), (to.Id, to.Rect));

        // The same again is no change, so no undo step.
        Assert.False(CopiedStyle.Changes(from, to));
    }

    [Fact]
    public void S24990_a_plain_widgets_style_takes_the_others_look_away()
    {
        var to = Dressed("clock");
        Assert.True(CopiedStyle.Apply(New("clock"), to));

        Assert.True(to.Background.SameAs(new FillChoice()));
        Assert.Null(to.BackgroundImage);
        Assert.Equal(1.0, to.Scale);
        Assert.False(to.Colours.IsSet);
    }

    [Fact]
    public void S24993_colours_go_by_role_and_a_role_the_source_lacks_stays()
    {
        var kinds = ModuleCatalog.Widgets.Select(d => New(d.Id.Value)).ToList();
        HashSet<ColourRole> Roles(WidgetInstance w) => [.. ModuleCatalog.Of(w.Kind).Colours(w.Config).Select(s => s.Role)];

        var pairs = 0;
        foreach (var source in kinds.Where(k => Roles(k).Count > 0))
        {
            foreach (var target in kinds.Where(k => Roles(k).Count > 0 && k.Kind != source.Kind))
            {
                var from = source.Clone();
                var to = target.Clone();
                foreach (var role in Roles(from))
                {
                    from.Colours = from.Colours.With(role, ColourPair.Of("#111111"));
                }

                foreach (var role in Roles(to))
                {
                    to.Colours = to.Colours.With(role, ColourPair.Of("#222222"));
                }

                _ = CopiedStyle.Apply(from, to);
                foreach (var role in Roles(to))
                {
                    Assert.True(to.Colours.Of(role).SameAs(ColourPair.Of(Roles(from).Contains(role) ? "#111111" : "#222222")), $"{source.Kind} to {target.Kind}: {role}");
                }

                // Nothing a kind has no slot for is ever stored on it.
                Assert.All(Enum.GetValues<ColourRole>().Where(r => to.Colours.Of(r).IsSet), r => Assert.Contains(r, Roles(to)));
                pairs++;
            }
        }

        Assert.True(pairs > 0);
    }

    /// <summary>A title bar's place is kept in the config, which an undo leaves alone but for it: found by --check paint-style.</summary>
    [Fact]
    public void S24996_one_undo_takes_the_whole_style_back_the_title_bars_place_too_and_what_is_shown_stays()
    {
        var (from, to) = (Dressed("cpu"), New("calendarAgenda"));
        var view = ViewState.Create("Home", new GridSpace(192, 108));
        view.Add(to);
        var state = new AppState { Views = [view] };
        var history = new LayoutHistory(state);
        var marks = StateMarks.Of(state);
        var widget = view.Find(to.Id)!;
        var was = ((IHeaded)widget.Config).Head.Place;
        Assert.NotEqual(HeadPlace.Bottom, was);

        // The title bar alone is a change of the arrangement, so a step.
        ((IHeaded)widget.Config).Head.Place = HeadPlace.Bottom;
        Assert.True(StateMarks.Of(state).Since(marks).Arranged);
        ((IHeaded)widget.Config).Head.Place = was;

        Assert.True(CopiedStyle.Apply(from, new WidgetInstance(widget)));
        Assert.True(history.Commit(state, UndoAction.Change));
        ((IHeaded)widget.Config).OwnTitle = "Typed since";
        Assert.NotNull(history.Undo(state));

        Assert.Equal((was, "Typed since"), (((IHeaded)widget.Config).Head.Place, ((IHeaded)widget.Config).OwnTitle));
        Assert.True(widget.Background.SameAs(new FillChoice()));
        Assert.NotNull(history.Redo(state));
        Assert.Equal(HeadPlace.Bottom, ((IHeaded)widget.Config).Head.Place);
    }

    /// <summary>Every kind onto every other: nothing throws, the box stays, and of the config only what a part names changes.</summary>
    [Fact]
    public void S24991_any_kinds_style_goes_onto_any_other_and_changes_nothing_it_shows()
    {
        var kinds = ModuleCatalog.Widgets.Select(d => d.Id.Value).ToList();
        foreach (var source in kinds)
        {
            var from = Dressed(source);
            foreach (var target in kinds)
            {
                var to = New(target);
                var (was, shows, place) = (to.Clone(), Json(to.Config), (to.Config as IHeaded)?.Head.Place);
                _ = CopiedStyle.Apply(from, to);

                Assert.Equal(was.Rect, to.Rect);
                Assert.True(to.Background.SameAs(from.Background));
                if (!WidgetScale.Applies(to.Config))
                {
                    Assert.Equal(was.Scale, to.Scale);
                }

                if (!Themia.Core.Widgets.ItemKinds.Draws(to))
                {
                    Assert.True(to.ItemTextColours.SameAs(was.ItemTextColours));
                }

                Assert.Equal(Themia.Core.Widgets.ItemKinds.ShowsFileIcons(from.Kind) && Themia.Core.Widgets.ItemKinds.ShowsFileIcons(to.Kind), to.IconTint.SameAs(from.IconTint));
                Assert.Equal(QuickSet.HasFade(from) && QuickSet.HasFade(to), to.NeverFades);
                Assert.Equal(TitleLook.Has(from) && TitleLook.Has(to), to.TitleFont == "Georgia" && to.TitleColours.SameAs(from.TitleColours));
                Assert.Equal(TitleLook.HasButtons(from) && TitleLook.HasButtons(to), to.TitleButtonsOnHover);
                if (to.Config is IHeaded now)
                {
                    now.Head.Place = place!.Value;
                }

                Assert.True(shows == Json(to.Config), $"{source} onto {target} changed what it shows");
                Assert.Empty(to.RepairLook());
            }
        }
    }
}
