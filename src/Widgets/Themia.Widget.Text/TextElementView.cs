using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.App.Shell;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Text;

/// <summary>
/// [S-10101] [S-24280] The person's words in their card: the header in the title bar, the body filling the card under it (<see cref="WordFill"/>);
/// without a header, or no bar, the body fills it alone. With neither, the widget's name and what to do. A double-click types over either where it stands.
/// </summary>
internal sealed partial class TextElementView : WordsView, IWidgetAligned, IWidgetContextActions
{
    private TextElementConfig _config = new();

    /// <summary>[S-24281] The body while it is typed over in the card; null: it is not.</summary>
    private string? _typing;

    public TextElementView()
        : base(barred: true)
    {
        BarRenames = RenameHeader;
        DoubleTapped += (_, args) =>
        {
            args.Handled = true;
            if (OverPart(HeaderPart, args.GetPosition(this)))
            {
                RenameHeader();
            }
            else if (!RolledUp)
            {
                TypeBody(args.GetPosition(this));
            }
        };
    }

    /// <summary>The role of the header where a low card says it over the body.</summary>
    private const string HeaderPart = WordFill.Title;

    protected override void OnApply(WidgetConfig config) => _config = config as TextElementConfig ?? new TextElementConfig();

    protected override string? Titled => _config.Title is { Length: > 0 } title ? title : null;

    /// <summary>[S-24281] Rename, as every title bar's, where a header stands.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => Titled is null || _config.Head.Place == HeadPlace.Hidden ? [] : [new(Glyphs.Rename, Str.Common_Rename.Text(), RenameHeader)];

    protected override WordPlan Arrange(double width, double height, WordMeasure measure)
        => WordFill.Arrange(Said(_config, GaveWay, _typing) with { Align = Align, Bare = Bare }, width, height, measure, Beside);

    protected override string Whole => string.Join('\n', Said(_config, header: true).Lines);

    /// <summary>[S-24281] The header typed over where it stands, in the bar or over the body.</summary>
    private void RenameHeader()
    {
        if (Beside != WordBar.None)
        {
            TypeBar(_config.Title, Keep);
        }
        else
        {
            TypeOver(HeaderPart, _config.Title, HeadLayout.MaxTitle, Keep);
        }

        void Keep(string? typed)
        {
            if (typed is not null && Surface is { IsPreview: false } surface)
            {
                _config.Title = typed;
                surface.RequestSave();
            }

            ApplyConfig(_config);
        }
    }

    /// <summary>[S-24281] The body typed over in the card, on the step its words take as they are typed: Enter starts a line, leaving it keeps it, Escape takes it back.</summary>
    private void TypeBody(Windows.Foundation.Point? at = null)
    {
        if (_typing is not null)
        {
            return;
        }

        _typing = _config.Text;
        TypeWords(_config.Text, string.Join('\n', Asked(Titled is not null && _config.Head.Place != HeadPlace.Hidden)), typed => _typing = TextElementConfig.Clean(typed), kept =>
        {
            _typing = null;
            if (kept is not null && Surface is { IsPreview: false } surface)
            {
                _config.Text = TextElementConfig.Clean(kept);
                surface.RequestSave();
            }

            ApplyConfig(_config);
        }, at);
    }

    /// <summary>[S-16431] [S-24473] What an empty body says, at rest and as it is typed in: under a header what to do alone.</summary>
    private static string[] Asked(bool titled) => titled ? [TextStr.Text_Why.Text()] : [TextStr.Text_Label.Text(), TextStr.Text_Why.Text()];

    /// <summary>[S-16431] [S-24280] What the card's body says for <paramref name="config"/>.</summary>
    /// <param name="header">The header stands over the body as a line of its own: the box has no room for its bar.</param>
    /// <param name="typing">The body as it is typed now, in place of the stored one.</param>
    internal static FilledWords Said(TextElementConfig config, bool header = false, string? typing = null)
    {
        var titled = config.Title.Length > 0 && (header || config.Head.Place != HeadPlace.Hidden);
        var body = TextElementConfig.Lines(typing ?? config.Text);
        if (body.Count == 0 && (typing is not null || !titled))
        {
            body = Asked(titled);
            return new FilledWords(header && titled ? [config.Title, .. body] : body) { Unset = true, Headed = header && titled };
        }

        return new FilledWords(header && titled ? [config.Title, .. body] : body)
        {
            Strong = config.Weight == TextWeight.Semibold,
            Headed = header && titled,
        };
    }
}
