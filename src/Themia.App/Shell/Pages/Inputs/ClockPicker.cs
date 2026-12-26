using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-20124] [S-23310] The time picker, one for every time picked: the time in large tiles, its hour and its minutes (AM and PM after them, as the user's clock
/// counts), and the dial (<see cref="ClockFace"/>) that sets the tile chosen. An hour picked goes on to the minutes; a tile goes back. The dial stands
/// beside the time where there is room, else under it. Letting go stores the time; any time is typed in the row's box too.
/// </summary>
internal static class ClockPicker
{
    /// <summary>Where the page keeps which tile of the row keyed <paramref name="key"/> is being set.</summary>
    public static string PartKey(string key) => key + "#part";

    /// <summary>[S-24011] Where the page keeps where the other end of the row's span stood as its dial opened.</summary>
    public static string SpanKey(string key) => key + "#span";

    public static FrameworkElement Of(IInputPage page, PageRow row, double width)
    {
        var moment = row.Moment!;
        var locale = Strings.Current;
        var use24 = RegionFormat.Current.Use24Hour;
        var time = moment.Time;
        var part = page.Typed.TryGetValue(PartKey(row.Key), out var kept) && kept == nameof(DialPart.Minute) ? DialPart.Minute : DialPart.Hour;

        // A time alone needs no day; of both, it waits for the day it falls on.
        var enabled = !row.Disabled && (moment.Parts != MomentParts.Both || moment.Date is not null);

        var tiles = P.MomentDialLeast + Fluent.Space6;
        var beside = width >= tiles + P.MomentDialLeast;
        var face = new ClockFace(beside ? Math.Min(P.MomentDial, width - tiles) : Math.Min(P.MomentDial, width), use24, moment.Step)
        {
            IsEnabled = enabled,
            Opacity = enabled ? 1 : P.GreyedOpacity,
            Tag = row.Key + "#dial",
        };

        Button Tile(string tag, double across, double tall)
        {
            var tile = MomentField.Cell(row.Key + tag, across, tall);
            tile.IsEnabled = enabled;
            return tile;
        }

        var hour = Tile("#hour", P.MomentTile, P.MomentTileTall);
        var minute = Tile("#minute", P.MomentTile, P.MomentTileTall);
        var am = Tile("#am", P.MomentHalf, P.MomentTileTall / 2);
        var pm = Tile("#pm", P.MomentHalf, P.MomentTileTall / 2);

        var colon = Fluent.Text(FamilyType.Regular(FamilyType.Big40), "TextFillColorSecondaryBrush");
        colon.Text = ":";
        colon.TextAlignment = TextAlignment.Center;
        colon.Width = Fluent.Space4;
        colon.VerticalAlignment = VerticalAlignment.Center;
        var head = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            FlowDirection = FlowDirection.LeftToRight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { hour, colon, minute },
        };
        if (!use24)
        {
            head.Children.Add(new StackPanel { Margin = new Thickness(Fluent.Space2, 0, 0, 0), Children = { am, pm } });
        }

        void Set(DialPart to)
        {
            part = to;
            page.Typed[PartKey(row.Key)] = to.ToString();
            Say();
        }

        void Keep(TimeOnly picked) => Do(() =>
        {
            void Store() => moment.Set(moment.Parts == MomentParts.Both ? moment.Date : null, picked);
            if (moment.Span is not { } span)
            {
                Store();
            }
            else if (picked != moment.Time)
            {
                page.Typed[SpanKey(row.Key)] = span.Pick(page.Typed.GetValueOrDefault(SpanKey(row.Key)), Store);

                // The hand goes to what was kept: a time its span has no room for is not.
                time = span.Read().Time;
                Say();
            }
        });

        void Half(bool afternoon)
        {
            time = MomentEntry.WithHalf(time, afternoon);
            Say();
            Keep(time.Value);
        }

        void Say()
        {
            Two(hour, time is { } h ? LocaleFormat.Digits(locale, MomentEntry.HourText(h.Hour, use24)) : "–", part == DialPart.Hour, Str.SettingsPages_Moment_Hour);
            Two(minute, time is { } m ? LocaleFormat.Digits(locale, m.Minute.ToString("00", CultureInfo.InvariantCulture)) : "–", part == DialPart.Minute, Str.SettingsPages_Moment_Minutes);
            Tell(am, LocaleFormat.Am(locale), FamilyType.Body, time is { Hour: < 12 });
            Tell(pm, LocaleFormat.Pm(locale), FamilyType.Body, time is { Hour: >= 12 });
            face.Show(part, time);
        }

        hour.Click += (_, _) => Set(DialPart.Hour);
        minute.Click += (_, _) => Set(DialPart.Minute);
        am.Click += (_, _) => Half(false);
        pm.Click += (_, _) => Half(true);
        face.Moved += moved =>
        {
            time = moved;
            Say();
        };
        face.Kept += (picked, pointer) =>
        {
            // The page may be drawn again by the write: what is set next is said first.
            if (pointer && part == DialPart.Hour)
            {
                Set(DialPart.Minute);
            }

            Keep(picked);
        };
        face.Entered += () => Set(DialPart.Minute);
        Say();

        var picker = new Grid();
        if (beside)
        {
            face.HorizontalAlignment = HorizontalAlignment.Right;
        }
        else
        {
            picker.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            picker.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            picker.RowSpacing = Fluent.Space3;
            face.HorizontalAlignment = HorizontalAlignment.Left;
            Grid.SetRow(face, 1);
        }

        picker.Children.Add(head);
        picker.Children.Add(face);
        return picker;
    }

    private static void Two(Button tile, string digits, bool chosen, Str name)
    {
        Tell(tile, digits, FamilyType.Regular(FamilyType.Big40), chosen);
        AutomationProperties.SetName(tile, name.Text() + ", " + digits);
    }

    /// <summary>A tile's words: the one chosen on a quiet ground in the accent's text, for the accent itself is the hand's.</summary>
    private static void Tell(Button tile, string text, TypeStep step, bool chosen)
    {
        var words = Fluent.Text(step);
        words.Text = text;
        words.Foreground = !tile.IsEnabled ? Family.Brush(ColourRole.TextDisabled)
            : chosen ? ShellBrush.Of(ShellRole.AccentText) : Family.Brush(ColourRole.TextSecondary);
        words.HorizontalAlignment = HorizontalAlignment.Center;
        words.VerticalAlignment = VerticalAlignment.Center;
        MomentField.Dress(tile, words, chosen ? Family.Brush(ColourRole.Track) : null);
        AutomationProperties.SetItemStatus(tile, chosen ? "selected" : string.Empty);
    }
}
