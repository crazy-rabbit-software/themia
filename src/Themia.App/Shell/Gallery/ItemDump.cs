#if DEBUG
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Bases.Picture;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-12831] Debug only: every card's item boxes beside a render (<c>--render widget … --layout-json &lt;out.json&gt;</c>), for
/// the item check (<c>scripts/item-check.py</c>, the owner's WR-2..WR-6): the card's box and its grid pitch, each item
/// (<see cref="ItemMark"/>) as the box it shows in the card (cut by the scroll viewer or clip it stands in), grouped by
/// the panel that lays it, [S-14813] a family row's optimal height on the card's grid (<c>o</c>: its natural in whole
/// cells, its one fixed size), a cut item's whole box (<c>fw</c>, <c>fh</c>), and the ink that stands in the card outside every item (texts,
/// glyphs, pictures, shapes), so the check can tell what stands over a list from a band over it. [S-6754] And every graph's plot (the one
/// <see cref="Chart"/>'s box), for the gap check (<c>scripts/gap-check.py</c>): a plot reaches the card's edges.
/// </summary>
internal static class ItemDump
{
    public static void Write(IReadOnlyList<WidgetCard> cards, IReadOnlyList<Themia.Core.Geometry.CheckedSize> tiers, string kind, string? state, UIElement page, string path)
    {
        using var stream = File.Create(path);
        using var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false });
        w.WriteStartObject();
        w.WriteString("kind", kind);
        w.WriteString("state", state ?? string.Empty);

        // [S-20606] The page in DIPs: a picture past the renderer's longest side comes back scaled down, so what a check
        // measures on it is the picture's width over this, never the raster scale alone.
        w.WriteStartArray("page");
        w.WriteNumberValue(Math.Round(page.ActualSize.X, 2));
        w.WriteNumberValue(Math.Round(page.ActualSize.Y, 2));
        w.WriteEndArray();
        w.WriteStartArray("cards");
        for (var i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            w.WriteStartObject();
            w.WriteString("tier", i < tiers.Count ? tiers[i].Name : "?");

            // [S-14300] Where the card stands in the picture (the page's DIPs), so a check crops the card itself: never a
            // card found by its alpha, which merges a size label over it and skips a card under 20 px.
            var at = card.TransformToVisual(page).TransformPoint(default);
            w.WriteNumber("x", Math.Round(at.X, 2));
            w.WriteNumber("y", Math.Round(at.Y, 2));
            w.WriteNumber("w", Math.Round(card.ActualWidth, 2));
            w.WriteNumber("h", Math.Round(card.ActualHeight, 2));
            w.WriteNumber("cell", Math.Round(card.CellPitch, 4));
            w.WriteNumber("scale", card.XamlRoot?.RasterizationScale ?? 1);

            var grid = new ItemGrid(card.CellPitch);

            // [S-14301] Where the card's content stands across: the alignment it draws where its kind aligns in its style
            // ([S-6583]), else centred (the owner's "Centred is fine": the leftover shared alike on both sides).
            w.WriteString("align", Across(card.Model));

            // [S-20606] For the design check: the whole card is one button (a quick setting, a power button).
            if (card.View is IWidgetButton)
            {
                w.WriteBoolean("button", true);
            }

            var items = new List<(FrameworkElement Item, Rect Box, bool Cut)>();
            var ink = new List<(FrameworkElement Part, Rect Box)>();
            var texts = new List<(FrameworkElement Part, Rect Box)>();
            var plots = new List<Rect>();
            var pictures = new List<Rect>();
            var fields = new List<Rect>();
            var marks = new List<Rect>();
            var cuts = new List<Rect>();
            var heads = new List<Rect>();
            var holds = new List<(FrameworkElement Part, Rect Box)>();
            var messages = new List<(MessageView View, Rect Box)>();
            if (card.View is { } view)
            {
                Walk(card, view, new Rect(0, 0, card.ActualWidth, card.ActualHeight), insideItem: false, items, ink, texts, plots, pictures, fields, marks, cuts, heads, holds, messages);
            }

            // [S-19321] Every part drawn out of its shape: a picture or a drawing stretched to fill a box of another
            // shape, or a transform that scales one axis more than the other.
            var distorted = new List<(string What, Rect Box)>();
            if (card.View is { } drawn)
            {
                Distorted(card, drawn, distorted);
            }

            // [S-18675] The card's own message (its Set up prompt, its waiting for a place) stands in the face's place beside
            // the view: it is the card's message as a view's own is, judged by the same rules.
            foreach (var own in card.OwnMessages())
            {
                Walk(card, own, new Rect(0, 0, card.ActualWidth, card.ActualHeight), insideItem: false, items, ink, texts, plots, pictures, fields, marks, cuts, heads, holds, messages);
            }

            var groups = new Dictionary<DependencyObject, int>();
            w.WriteStartArray("items");
            foreach (var (item, box, cut) in items)
            {
                var parent = VisualTreeHelper.GetParent(item) ?? item;
                if (!groups.TryGetValue(parent, out var group))
                {
                    group = groups.Count;
                    groups[parent] = group;
                }

                w.WriteStartObject();
                w.WriteString("t", item.GetType().Name);
                w.WriteNumber("g", group);
                Box(w, box);

                // [S-14813] A family row's optimal height: its lines' natural in whole cells of the card's grid.
                if ((item as RowBlock ?? (item as Border)?.Child as RowBlock) is { } row)
                {
                    // [S-17332] A row whose face is the item base's item is that item's row in its density (60, 40, 30), not
                    // the family row's lines.
                    var natural = KitItemFace.FaceOf(row) is { } face && Themia.Sdk.Items.ItemDensities.IsRow(face.Arrangement)
                        ? Themia.Sdk.Items.ItemLayout.RowNatural(Themia.Sdk.Items.ItemDensities.Of(face.Arrangement))
                        : Themia.Sdk.Kit.FamilyShape.RowHeight(row.Lines);
                    // The boxes are the card's as drawn; under a widget scale the view's own lengths are smaller by it (WR-6: 40 is five whole
                    // cells of the desktop, 50, at 1.05).
                    w.WriteNumber("o", Math.Round(ItemSize.Optimal(natural, grid) * GridGeometry.CellDip / card.CellPitch, 2));
                }

                // [S-16438] An item drawn as a cell of fixed size (the item base's Grid and Row list): the checks read a line
                // of one such cell as a short list, the room at its right the list's (owner, 2026-11-23: "Fixed, gap at right").
                if (item is Themia.Sdk.WinUI.Items.ItemView { Arrangement: Themia.Sdk.Items.ItemStyle.Grid or Themia.Sdk.Items.ItemStyle.RowList })
                {
                    w.WriteBoolean("cell", true);
                }

                // [S-22702] Items that share the card's width are alike in what they draw: the outer boxes run on to the card's edge.
                if (item is Themia.Sdk.WinUI.Items.ItemView { DrawnWidth: { } drawnWide })
                {
                    w.WriteNumber("dw", Math.Round(drawnWide, 2));
                }

                // [S-20606] An item on a ground of its own: on a Transparent card its edge is what lines up, not its text.
                if (Grounded(item))
                {
                    w.WriteBoolean("fill", true);
                }

                // [S-21608] How strongly an item the card's edge cuts is drawn: its list fades it there.
                if (item.Opacity < 1)
                {
                    w.WriteNumber("op", Math.Round(item.Opacity, 2));
                }

                if (cut)
                {
                    // [S-14813] The cut item's whole box, so the check holds it to the fixed size.
                    w.WriteBoolean("cut", true);
                    if (Place(card, item) is { } whole)
                    {
                        w.WriteNumber("fw", Math.Round(whole.Width, 2));
                        w.WriteNumber("fh", Math.Round(whole.Height, 2));
                    }
                }

                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteStartArray("ink");
            foreach (var (part, box) in ink)
            {
                w.WriteStartObject();
                w.WriteString("t", part.GetType().Name);
                Box(w, box);

                // [S-18720] Drawn inside a picture base's picture: the picture itself, never a mark over the item's text.
                if (InBasePicture(part))
                {
                    w.WriteBoolean("pic", true);
                }

                // [S-19321] A text's letters, as the texts in the items have them.
                if (Letters(card, part) is { } letters && Intersect(letters, box) is { } shown)
                {
                    w.WritePropertyName("ink");
                    w.WriteStartObject();
                    Box(w, shown);
                    w.WriteEndObject();
                }

                Read(w, card, part);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // The texts inside the items, for a mark that stands over one (a status glyph over a row's value). [S-14317] With
            // each its letters' own box (`ink`: its box less its side bearings and the leading over and under its line), what
            // a mark may not stand over: a reading placed by its ink reaches past it with its box alone.
            w.WriteStartArray("texts");
            foreach (var (part, box) in texts)
            {
                w.WriteStartObject();
                w.WriteString("t", part.GetType().Name);
                Box(w, box);
                if (Letters(card, part) is { } letters && Intersect(letters, box) is { } shown)
                {
                    w.WritePropertyName("ink");
                    w.WriteStartObject();
                    Box(w, shown);
                    w.WriteEndObject();
                }

                Read(w, card, part);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-6754] Each chart's plot as it shows in the card.
            w.WriteStartArray("plots");
            foreach (var box in plots)
            {
                w.WriteStartObject();
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-16514] Each picture filling its box (a cover) as it shows in the card.
            w.WriteStartArray("pictures");
            foreach (var box in pictures)
            {
                w.WriteStartObject();
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-14303] Each free field (an editor's box, a drawing pad) as it shows in the card.
            w.WriteStartArray("fields");
            foreach (var box in fields)
            {
                w.WriteStartObject();
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-14302] Each mark over the content (the sources' problem glyph, KitStatus): no ink of the content's own.
            w.WriteStartArray("marks");
            foreach (var box in marks)
            {
                w.WriteStartObject();
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-14304] Each text cut with its ellipsis at the width it was given, as it shows in the card.
            w.WriteStartArray("cuts");
            foreach (var box in cuts)
            {
                w.WriteStartObject();
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-14319] Each held reading's box (its template's ink across); [S-15675] and its template's ink down (`ink`), the
            // place every value it shows stands in from top to foot: a "42" whose figures sit flat on the baseline stands where
            // the round "88" of its template does.
            w.WriteStartArray("holds");
            foreach (var (part, box) in holds)
            {
                w.WriteStartObject();
                Box(w, box);
                if (TemplateInk(card, part) is { } template && Intersect(template, box) is { } letters)
                {
                    w.WritePropertyName("ink");
                    w.WriteStartObject();
                    Box(w, letters);
                    w.WriteEndObject();
                }

                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-14314] Each column's head (the month's weekday letters' box, the column's across).
            w.WriteStartArray("heads");
            foreach (var box in heads)
            {
                w.WriteStartObject();
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-18675] The message base where it stands in place of the face: its box, its form and tone, its parts' boxes
            // in the card, and whether its action or its sentence is cut (by their natural widths), for the checks' message
            // rules (inset from every edge, centred, the action uncut, the sentence on a second line where one fits).
            w.WriteStartArray("messages");
            foreach (var (message, box) in messages)
            {
                if (message.Laid is not { } lay)
                {
                    continue;
                }

                w.WriteStartObject();
                Box(w, box);
                w.WriteString("form", lay.Form.ToString().ToLowerInvariant());
                w.WriteString("tone", message.State?.Kind.ToString().ToLowerInvariant() ?? string.Empty);
                var m = message.Measured;
                foreach (var (name, part) in new[] { ("glyph", lay.Glyph), ("name", lay.Name), ("sentence", lay.Sentence), ("detail", lay.Detail), ("action", lay.Action) })
                {
                    if (part.Width > 0 && part.Height > 0)
                    {
                        w.WritePropertyName(name);
                        w.WriteStartObject();
                        Box(w, new Rect(box.X + part.X, box.Y + part.Y, part.Width, part.Height));
                        w.WriteEndObject();
                    }
                }

                w.WriteBoolean("actionCut", lay.Action.Width > 0 && lay.Action.Width + 0.5 < m.Action(lay.Label, lay.Small) * lay.Scale);
                if (lay.Wording >= 0 && m.Wordings[lay.Wording] is var words)
                {
                    // The space a line breaks at is not drawn.
                    var text = lay.Caption ? words.Caption : words.Body;
                    w.WriteBoolean("sentenceCut", (lay.Sentence.Width * lay.SentenceLines) + 0.5 < (text.Width - ((lay.SentenceLines - 1) * text.Space)) * lay.Scale);
                    w.WriteString("says", message.Said[lay.Wording]);
                    w.WriteNumber("step", (lay.Caption ? FamilyType.Caption : FamilyType.Body).FontSize * lay.Scale);
                }
                else
                {
                    w.WriteBoolean("sentenceCut", false);
                }

                w.WriteNumber("lines", lay.SentenceLines);
                w.WriteEndObject();
            }

            w.WriteEndArray();

            // [S-18720] Each picture base in the card: its picture, the foot item's room (over the picture on the scrim, or under
            // it) and its chip where they show, so the item check judges the base's item by the base's rules.
            w.WriteStartArray("pictureBase");
            if (card.View is { } faced)
            {
                foreach (var pv in Under<PictureView>(faced))
                {
                    if (Shown(pv) && Place(card, pv.Picture) is { } picture)
                    {
                        w.WriteStartObject();
                        w.WritePropertyName("picture");
                        w.WriteStartObject();
                        Box(w, picture);
                        w.WriteEndObject();
                        w.WriteBoolean("over", pv.Spec.At == Themia.Sdk.Bases.Picture.PictureItemAt.Over);
                        foreach (var (name, part) in new[] { ("foot", pv.FootPart), ("chip", pv.ChipPart) })
                        {
                            if (Shown(part) && Place(card, part) is { } partBox)
                            {
                                w.WritePropertyName(name);
                                w.WriteStartObject();
                                Box(w, partBox);
                                w.WriteEndObject();
                            }
                        }

                        w.WriteEndObject();
                    }
                }
            }

            w.WriteEndArray();

            // [S-20606] For the design check: the title bar where it is drawn, with its words, and each item's picture (an app's
            // or a file's icon, a person's monogram) as it shows; a lead that is a font glyph is dumped with the texts.
            if (card.View is { } headed && Under<HeadView>(headed).FirstOrDefault(Shown) is { } head && Place(card, head) is { } bar
                && Intersect(bar, Seen(card, head)) is { } barShown)
            {
                w.WritePropertyName("head");
                w.WriteStartObject();
                Box(w, barShown);
                w.WriteString("tx", Shown(head.Words) ? head.Title : string.Empty);
                w.WriteEndObject();
            }

            w.WriteStartArray("leads");
            foreach (var picture in card.View is { } led ? Leads(led) : [])
            {
                if (Shown(picture) && Place(card, picture) is { } whole && Intersect(whole, Seen(card, picture)) is not null)
                {
                    w.WriteStartObject();
                    Box(w, whole);
                    w.WriteEndObject();
                }
            }

            w.WriteEndArray();

            w.WriteStartArray("distort");
            foreach (var (what, box) in distorted)
            {
                w.WriteStartObject();
                w.WriteString("t", what);
                Box(w, box);
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    /// <summary>
    /// [S-19321] The parts under <paramref name="node"/> drawn wider or taller than their shape (owner, 2026-12-13: "the
    /// shape of an image or icon should keep its aspect rati[o]"): an image, a view box or an image brush that fills its
    /// box (<see cref="Stretch.Fill"/>), a path whose drawing is stretched into a box of another shape, and the first part
    /// whose transform to the card scales one axis more than the other (its children, drawn by it, are not named again).
    /// </summary>
    private static void Distorted(UIElement card, DependencyObject node, List<(string What, Rect Box)> found)
    {
        if (node is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        if (node is FrameworkElement fe && fe.ActualWidth > 0.5 && fe.ActualHeight > 0.5 && Place(card, fe) is { } box)
        {
            // A plain box (a bar's fill, a level's rectangle) has no shape to keep: its length is its value.
            if (Skewed(card, fe) && !Plain(fe))
            {
                found.Add(($"{fe.GetType().Name} scaled unevenly", box));
                return;
            }

            var what = fe switch
            {
                Image { Stretch: Stretch.Fill } => "Image filled",
                Viewbox { Stretch: Stretch.Fill } => "Viewbox filled",
                Microsoft.UI.Xaml.Shapes.Path { Stretch: Stretch.Fill, Data: { } data } when Unlike(data.Bounds, fe) => "Path filled",
                Border { Background: ImageBrush { Stretch: Stretch.Fill } } => "image brush filled",
                Panel { Background: ImageBrush { Stretch: Stretch.Fill } } => "image brush filled",
                Shape { Fill: ImageBrush { Stretch: Stretch.Fill } } => "image brush filled",
                _ => null,
            };

            if (what is not null)
            {
                found.Add((what, box));
            }
        }

        var n = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < n; i++)
        {
            Distorted(card, VisualTreeHelper.GetChild(node, i), found);
        }
    }

    /// <summary>A box drawn as a fill alone: a rectangle, or a border or panel with nothing in it.</summary>
    private static bool Plain(FrameworkElement fe)
        => fe is Rectangle
            || (fe is Border { Child: null } border && border.Background is not ImageBrush)
            || (fe is Panel { Children.Count: 0 } panel && panel.Background is not ImageBrush);

    /// <summary>Whether a drawing of <paramref name="bounds"/> filling <paramref name="box"/>'s box is drawn out of its shape (more than 2 %).</summary>
    private static bool Unlike(Rect bounds, FrameworkElement box)
        => bounds.Width > 0.01 && bounds.Height > 0.01
            && Math.Abs(Math.Log((box.ActualWidth / box.ActualHeight) / (bounds.Width / bounds.Height))) > 0.02;

    /// <summary>Whether <paramref name="fe"/> is drawn in the card scaled more along one axis than the other (more than 1 %).</summary>
    private static bool Skewed(UIElement card, FrameworkElement fe)
    {
        try
        {
            // A square stays a square under a uniform scale and a quarter turn; its bounds under any turn stay square too.
            var square = fe.TransformToVisual(card).TransformBounds(new Rect(0, 0, 100, 100));
            return square.Width > 0.01 && square.Height > 0.01 && Math.Abs(Math.Log(square.Width / square.Height)) > 0.01;
        }
        catch (ArgumentException)
        {
            // ignore: not in the card's tree any more (a closing popup's part); nothing to judge
            return false;
        }
    }

    /// <summary>
    /// [S-15675] A held reading's template's ink down as it stands in the card: its whole box (not cut by the card) less the
    /// room its ink leaves over and under it (<see cref="Ink.Of"/>, measured on its template as the block that scales it
    /// measures it), at the box's scale in the card; null where its ink is not measured.
    /// </summary>
    private static Rect? TemplateInk(UIElement card, FrameworkElement part)
    {
        var line = Ink.Of(part).Ink;
        if (!(part.ActualHeight > 0) || (line.Over <= 0 && line.Under <= 0) || Place(card, part) is not { } box)
        {
            return null;
        }

        var k = box.Height / part.ActualHeight;
        var height = box.Height - ((line.Over + line.Under) * k);
        return height > 0 ? new Rect(box.X, box.Y + (line.Over * k), box.Width, height) : null;
    }

    /// <summary>Every <typeparamref name="T"/> under <paramref name="node"/>, itself included.</summary>
    private static IEnumerable<T> Under<T>(DependencyObject node)
        where T : DependencyObject
    {
        if (node is T found)
        {
            yield return found;
        }

        var n = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < n; i++)
        {
            foreach (var inner in Under<T>(VisualTreeHelper.GetChild(node, i)))
            {
                yield return inner;
            }
        }
    }

    /// <summary>
    /// [S-20606] The pictures the items under <paramref name="node"/> lead with: a lead slot that draws one (never its glyph
    /// alone), and any other image in an item. Outside the items an image is the card's ink.
    /// </summary>
    private static IEnumerable<FrameworkElement> Leads(DependencyObject node, bool insideItem = false)
    {
        if (node is ItemLeadSlot slot)
        {
            if (slot.Children.OfType<FrameworkElement>().Any(c => c is not FontIcon && Shown(c) && (c is not Themia.Sdk.WinUI.IconSlot { Source: null })))
            {
                yield return slot;
            }

            yield break;
        }

        insideItem |= ItemMark.IsItem(node);
        if (insideItem && node is Image { Source: not null } or Shape { Fill: ImageBrush } or Border { Background: ImageBrush })
        {
            yield return (FrameworkElement)node;
            yield break;
        }

        var n = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < n; i++)
        {
            foreach (var inner in Leads(VisualTreeHelper.GetChild(node, i), insideItem))
            {
                yield return inner;
            }
        }
    }

    /// <summary>[S-20606] Whether <paramref name="item"/> draws a ground of its own (a fill that is not clear).</summary>
    private static bool Grounded(FrameworkElement item)
        => item switch
        {
            Panel panel => panel.Background,
            Border border => border.Background,
            Control control => control.Background,
            _ => null,
        } is { Opacity: > 0 } brush && brush is not SolidColorBrush { Color.A: 0 };

    /// <summary>[S-20606] Whether <paramref name="part"/> stands in a control that is pressed: a button, a switch, a tool (a named square on its glyph).</summary>
    private static bool InButton(UIElement card, DependencyObject part)
    {
        for (DependencyObject? node = part; node is not null && !ReferenceEquals(node, card); node = VisualTreeHelper.GetParent(node))
        {
            if (node is ButtonBase or ToggleSwitch || (node is Border { Child: FontIcon, Width: > 0 } tool && ToolTipService.GetToolTip(tool) is not null))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether <paramref name="element"/> and every element over it show (visible, with a size).</summary>
    private static bool Shown(FrameworkElement element)
    {
        if (!(element.ActualWidth > 0) || !(element.ActualHeight > 0))
        {
            return false;
        }

        for (DependencyObject? node = element; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is UIElement { Visibility: not Visibility.Visible } or UIElement { Opacity: <= 0 })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>[S-18720] Whether <paramref name="part"/> is drawn inside a picture base's picture (the picture, a widget's drawing in it).</summary>
    private static bool InBasePicture(FrameworkElement part)
    {
        var parts = new List<PicturePart>();
        for (DependencyObject? node = part; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is PicturePart picture)
            {
                parts.Add(picture);
            }
            else if (node is PictureView view)
            {
                return parts.Contains(view.Picture);
            }
        }

        return false;
    }

    /// <summary>[S-14301] The card's content alignment as the check reads it: left, center or right.</summary>
    private static string Across(WidgetInstance widget)
        => !ContentAlignment.Applies(widget) ? "center" : ContentAlignment.Shown(widget) switch
        {
            ContentAlign.Right => "right",
            ContentAlign.Center => "center",
            _ => "left",
        };

    private static void Box(Utf8JsonWriter w, Rect box)
    {
        w.WriteNumber("x", Math.Round(box.X, 2));
        w.WriteNumber("y", Math.Round(box.Y, 2));
        w.WriteNumber("w", Math.Round(box.Width, 2));
        w.WriteNumber("h", Math.Round(box.Height, 2));
    }

    private static bool IsShadow(Brush ink) => DesignApplier.ResourceOf(ink) == "ThemiaInkShadowBrush";

    /// <summary>The items and the free ink under <paramref name="node"/>, each as it shows inside <paramref name="clip"/> (card coordinates).</summary>
    private static void Walk(UIElement card, DependencyObject node, Rect clip, bool insideItem, List<(FrameworkElement, Rect, bool)> items, List<(FrameworkElement, Rect)> ink, List<(FrameworkElement, Rect)> texts, List<Rect> plots, List<Rect> pictures, List<Rect> fields, List<Rect> marks, List<Rect> cuts, List<Rect> heads, List<(FrameworkElement, Rect)> holds, List<(MessageView, Rect)> messages, bool inRow = false)
    {
        if (node is UIElement { Visibility: not Visibility.Visible } || node is UIElement { Opacity: <= 0 })
        {
            return;
        }

        // [S-25146] The shadow of a text or a glyph is no second one over it.
        if ((node is TextBlock { Foreground: { } cast } && IsShadow(cast)) || (node is IconElement { Foreground: { } thrown } && IsShadow(thrown)))
        {
            return;
        }

        if (node is FrameworkElement fe && fe.ActualWidth > 0 && fe.ActualHeight > 0 && Place(card, fe) is { } box)
        {
            var shown = Intersect(box, clip);
            if (shown is null)
            {
                return;
            }

            // A curve its owner laid out on the chart's parts (the forecast's, over its day columns) is no plot of its own;
            // a plot drawn off the chart (the screen-time chart's bars) is marked one.
            // [S-22708] Nor is the small graph in a row of a list (an adapter's): the row's rules hold it.
            if (!inRow && (fe is Chart { Model.Laid: false } || PlotMark.IsPlot(fe)))
            {
                plots.Add(shown.Value);
            }

            if (PictureMark.IsPicture(fe))
            {
                pictures.Add(shown.Value);
            }

            if (FieldMark.IsField(fe))
            {
                fields.Add(shown.Value);
            }

            if (fe is KitStatus)
            {
                marks.Add(shown.Value);
            }

            if (fe is MessageView message)
            {
                messages.Add((message, box));
            }

            if (HeadMark.IsHead(fe))
            {
                heads.Add(shown.Value);
            }

            if (HoldMark.IsHeld(fe))
            {
                holds.Add((fe, shown.Value));
            }

            if (fe is TextBlock { IsTextTrimmed: true })
            {
                cuts.Add(shown.Value);
            }

            inRow |= fe is Themia.Sdk.WinUI.Items.ItemView { Arrangement: Themia.Sdk.Items.ItemStyle.ChartRows };
            if (!insideItem && ItemMark.IsItem(fe))
            {
                var cut = shown.Value.Width < box.Width - 0.5 || shown.Value.Height < box.Height - 0.5;
                items.Add((fe, shown.Value, cut));
                insideItem = true;
            }
            else if (!insideItem && fe is TextBlock { Text.Length: > 0 } or FontIcon or Image or Shape or ButtonBase or TextBox or ProgressRing)
            {
                ink.Add((fe, shown.Value));
            }
            else if (insideItem && fe is TextBlock text && (text.Text.Length > 0 || text.Inlines.Count > 0))
            {
                texts.Add((fe, shown.Value));
            }

            // What a scroll viewer or a clip shows of its content is its own box.
            if (fe is ScrollViewer or ScrollContentPresenter || fe.Clip is not null)
            {
                clip = shown.Value;
            }
        }

        var n = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < n; i++)
        {
            Walk(card, VisualTreeHelper.GetChild(node, i), clip, insideItem, items, ink, texts, plots, pictures, fields, marks, cuts, heads, holds, messages, inRow);
        }
    }

    /// <summary>
    /// [S-20606] What a text or a glyph reads as, for the size check (<c>scripts/size-check.py</c>), in the card's DIPs: its
    /// words (<c>tx</c>) or its glyph's code (<c>gl</c>), the size it is drawn at with every scale round it (<c>fs</c>, its
    /// smallest run's; <c>fx</c>, its largest's where they differ), how much of its ink is hidden at its left, top, right and
    /// foot (<c>hid</c>) by what it is seen through (<c>see</c>), the letters that stand before its ellipsis (<c>kept</c>, a text of one line), and the
    /// width it needs and the one it has where it is cut without one (<c>need</c>: the whole line, or the longest word of a
    /// text that wraps). For the design check, the size it is set at where a scale round it draws it at another (<c>set</c>), and
    /// whether it stands in a button (<c>btn</c>).
    /// </summary>
    private static void Read(Utf8JsonWriter w, UIElement card, FrameworkElement part)
    {
        if (part is not (TextBlock or FontIcon) || ScaleIn(card, part) is not { } scale || Place(card, part) is not { } whole)
        {
            return;
        }

        var ink = Letters(card, part) ?? whole;
        var seen = Seen(card, part);
        var hidden = new[] { seen.X - ink.X, seen.Y - ink.Y, ink.Right - seen.Right, ink.Bottom - seen.Bottom };
        if (hidden.Any(h => h > 0.3))
        {
            w.WriteStartArray("hid");
            foreach (var h in hidden)
            {
                w.WriteNumberValue(Math.Round(Math.Max(0, h), 2));
            }

            w.WriteEndArray();
            w.WritePropertyName("see");
            w.WriteStartObject();
            Box(w, seen);
            w.WriteEndObject();
        }

        if (InButton(card, part))
        {
            w.WriteBoolean("btn", true);
        }

        void Set(double size)
        {
            if (Math.Abs(scale - 1) > 0.002)
            {
                w.WriteNumber("set", Math.Round(size, 2));
            }
        }

        if (part is FontIcon icon)
        {
            w.WriteString("gl", Code(icon.Glyph));
            w.WriteNumber("fs", Math.Round(icon.FontSize * scale, 2));
            Set(icon.FontSize);
            return;
        }

        var text = (TextBlock)part;
        var runs = text.Inlines.OfType<Microsoft.UI.Xaml.Documents.Run>().Where(r => !string.IsNullOrWhiteSpace(r.Text)).ToList();
        var words = text.Text.Length > 0 ? text.Text : string.Concat(text.Inlines.OfType<Microsoft.UI.Xaml.Documents.Run>().Select(r => r.Text));
        w.WriteString(IsSymbol(text) ? "gl" : "tx", IsSymbol(text) ? Code(words) : words.Length > 80 ? words[..80] : words);
        var sizes = runs.Count > 0 ? runs.Select(r => r.FontSize).ToList() : [text.FontSize];
        w.WriteNumber("fs", Math.Round(sizes.Min() * scale, 2));
        Set(sizes.Min());
        if (sizes.Max() > sizes.Min())
        {
            w.WriteNumber("fx", Math.Round(sizes.Max() * scale, 2));
        }

        // A text of several looks (a value and its unit) is never cut by its letters: only one look is measured.
        if (runs.Count != 1 || IsSymbol(text))
        {
            return;
        }

        double Width(string letters)
        {
            var probe = new TextBlock
            {
                Text = letters,
                FontFamily = runs[0].FontFamily,
                FontSize = runs[0].FontSize,
                FontWeight = runs[0].FontWeight,
                FontStyle = runs[0].FontStyle,
                FontStretch = text.FontStretch,
                CharacterSpacing = text.CharacterSpacing,
            };
            Microsoft.UI.Xaml.Documents.Typography.SetNumeralAlignment(probe, Microsoft.UI.Xaml.Documents.Typography.GetNumeralAlignment(text));
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return probe.DesiredSize.Width;
        }

        var room = Math.Max(0, text.ActualWidth - text.Padding.Left - text.Padding.Right);
        if (text.IsTextTrimmed)
        {
            // A text of several lines says more than its last one cuts: only one line's letters are counted.
            if (text.ActualHeight < text.FontSize * 2)
            {
                w.WriteNumber("kept", CutLetters.Kept(words, Width, room + 0.5));
            }
        }
        else if (text.TextWrapping != TextWrapping.WrapWholeWords || text.TextTrimming == TextTrimming.None)
        {
            // (Whole words with a trimming: a word too long for its line ends with an ellipsis there, as Windows names a file.)
            var needs = text.TextWrapping == TextWrapping.NoWrap
                ? words.Split('\n').Max(Width)
                : words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Width).DefaultIfEmpty(0).Max();
            if (needs > room + 1)
            {
                w.WriteStartArray("need");
                w.WriteNumberValue(Math.Round(needs * scale, 2));
                w.WriteNumberValue(Math.Round(room * scale, 2));
                w.WriteEndArray();
            }
        }
    }

    private static bool IsSymbol(TextBlock text)
        => text.FontFamily?.Source is { } family && (family.Contains("Icons", StringComparison.OrdinalIgnoreCase) || family.Contains("MDL2", StringComparison.OrdinalIgnoreCase));

    private static string Code(string glyph)
        => glyph.Length > 0 ? char.ConvertToUtf32(glyph, 0).ToString("X4", System.Globalization.CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>What <paramref name="fe"/> is scaled by in the card (its height's, turned or not); null for a part not in its tree.</summary>
    private static double? ScaleIn(UIElement card, FrameworkElement fe)
    {
        try
        {
            return fe.TransformToVisual(card).TransformBounds(new Rect(0, 0, 100, 100)).Height / 100;
        }
        catch (ArgumentException)
        {
            // ignore: not in the card's tree any more (a closing popup's part); it reads as nothing
            return null;
        }
    }

    /// <summary>
    /// The part of the card <paramref name="part"/> can show in: the card, cut to every scroller and clip over the part and to
    /// the slot of each element laid out larger than its slot (the layout cuts such an element there; one that fits, one a
    /// canvas holds or one moved by a transform is not cut).
    /// </summary>
    private static Rect Seen(UIElement card, FrameworkElement part)
    {
        var seen = new Rect(0, 0, card.ActualSize.X, card.ActualSize.Y);
        for (DependencyObject? node = part; node is not null && !ReferenceEquals(node, card); node = VisualTreeHelper.GetParent(node))
        {
            if (node is not FrameworkElement fe || Place(card, fe) is not { } box)
            {
                continue;
            }

            if (!ReferenceEquals(fe, part) && (fe is ScrollViewer or ScrollContentPresenter || fe.Clip is not null))
            {
                seen = Cut(seen, box);
            }

            if (VisualTreeHelper.GetParent(fe) is UIElement parent and not (Canvas or ScrollContentPresenter) && fe.RenderTransform is null)
            {
                var slot = LayoutInformation.GetLayoutSlot(fe);
                if (fe.ActualWidth + fe.Margin.Left + fe.Margin.Right > slot.Width + 0.5 || fe.ActualHeight + fe.Margin.Top + fe.Margin.Bottom > slot.Height + 0.5)
                {
                    seen = Cut(seen, parent.TransformToVisual(card).TransformBounds(slot));
                }
            }
        }

        return seen;
    }

    private static Rect Cut(Rect a, Rect b) => Intersect(a, b) ?? new Rect(b.X, b.Y, 0, 0);

    /// <summary>
    /// [S-14317] A text's letters as they show in the card: its box less its side bearings (<see cref="Ink.Of"/>) and
    /// the leading over its first ink and under its last (the same read), both read without its margin; null for a
    /// part that is no plain text.
    /// </summary>
    private static Rect? Letters(UIElement card, FrameworkElement part)
    {
        if (part is not TextBlock text || !(text.ActualWidth > 0) || !(text.ActualHeight > 0))
        {
            return null;
        }

        var margin = text.Margin;
        var read = Ink.Of(text);
        var (left, right) = (read.Left, read.Right);
        var line = read.Ink;
        var l = Math.Clamp(left - margin.Left, 0, text.ActualWidth);
        var r = Math.Clamp(right - margin.Right, 0, text.ActualWidth - l);
        var o = Math.Clamp(line.Over - margin.Top, 0, text.ActualHeight);
        var u = Math.Clamp(line.Under - margin.Bottom, 0, text.ActualHeight - o);
        try
        {
            return text.TransformToVisual(card).TransformBounds(new Rect(LinesAt(text) + l, o, text.ActualWidth - l - r, text.ActualHeight - o - u));
        }
        catch (ArgumentException)
        {
            // ignore: not in the card's tree any more (a closing popup's part); its box stands for it
            return null;
        }
    }

    /// <summary>
    /// [S-20606] Where the lines of a text start in its own box: a text that fills its slot, or one held to a least width (a
    /// value in the room of its widest), is as wide as its lines by its <see cref="FrameworkElement.ActualWidth"/>, and
    /// draws them in the middle or at the end of that room.
    /// </summary>
    private static double LinesAt(FrameworkElement fe)
    {
        if (fe is not TextBlock text)
        {
            return 0;
        }

        var laid = text.HorizontalAlignment == HorizontalAlignment.Stretch
            ? LayoutInformation.GetLayoutSlot(text).Width - text.Margin.Left - text.Margin.Right
            : double.IsFinite(text.Width) ? text.Width : text.MinWidth;
        var spare = Math.Max(0, laid - text.ActualWidth);
        return text.TextAlignment switch
        {
            TextAlignment.Center => spare / 2,
            TextAlignment.Right or TextAlignment.End => spare,
            _ => 0,
        };
    }

    private static Rect? Place(UIElement card, FrameworkElement fe)
    {
        try
        {
            return fe.TransformToVisual(card).TransformBounds(new Rect(LinesAt(fe), 0, fe.ActualWidth, fe.ActualHeight));
        }
        catch (ArgumentException)
        {
            // ignore: not in the card's tree any more (a closing popup's part); nothing to place
            return null;
        }
    }

    private static Rect? Intersect(Rect a, Rect b)
    {
        var x = Math.Max(a.X, b.X);
        var y = Math.Max(a.Y, b.Y);
        var r = Math.Min(a.X + a.Width, b.X + b.Width);
        var bottom = Math.Min(a.Y + a.Height, b.Y + b.Height);
        return r - x > 0.01 && bottom - y > 0.01 ? new Rect(x, y, r - x, bottom - y) : null;
    }
}
#endif
