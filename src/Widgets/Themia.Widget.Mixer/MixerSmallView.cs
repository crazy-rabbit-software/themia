using Microsoft.UI.Xaml;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Mixer;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.App.Widgets;

/// <summary>[S-21020] The mixer in a card too small for its list, drawn as <see cref="MixerCard.Small"/> says; it is read, nothing in it is pressed.</summary>
internal sealed partial class MixerSmallView : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly CardTexts _texts = new();
    private readonly FrameworkElement _silent = Family.Glyph(Glyphs.Speakers, role: ColourRole.TextTertiary);
    private readonly Func<MixerRow, FrameworkElement> _icon;
    private List<(string Key, FrameworkElement Icon)> _icons = [];
    private IReadOnlyList<MixerRow> _heard = [];
    private string _title = string.Empty;
    private bool _bare;
    private bool _pictures;
    private string? _problem;

    /// <param name="icon">An app's icon at the family's small size.</param>
    public MixerSmallView(Func<MixerRow, FrameworkElement> icon) => _icon = icon;

    /// <summary>Show the apps that are <paramref name="heard"/>, in the list's order; <paramref name="pictures"/> whether one of them has an icon to show, <paramref name="problem"/> why there is no sound to list.</summary>
    public void Show(IReadOnlyList<MixerRow> heard, string title, bool bare, bool pictures, string? problem)
    {
        (_heard, _title, _bare, _pictures, _problem) = (heard, title, bare, pictures, problem);
        Again();
    }

    protected override void Lay(double width, double height)
    {
        var plan = MixerCard.Small(width, height, _ruler.Wide, _bare, _title, _heard.Count, _pictures, _problem);
        _texts.Draw(plan.Texts, Put);
        Put(_silent, plan.Glyph);
        for (var i = 0; i < plan.Icons.Count; i++)
        {
            Put(Icon(_heard[i]), plan.Icons[i]);
        }
    }

    /// <summary>One icon an app, kept while it is heard: a snapshot never reads it again.</summary>
    private FrameworkElement Icon(MixerRow row)
    {
        var at = _icons.FindIndex(i => i.Key == row.Key);
        if (at < 0)
        {
            at = _icons.Count;
            _icons.Add((row.Key, _icon(row)));
        }

        return _icons[at].Icon;
    }
}
