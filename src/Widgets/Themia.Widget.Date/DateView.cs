using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Date;

/// <summary>
/// [S-10800] [S-10803] Today in its style: the face laid out at the step its Size names, then scaled up as one until its
/// ink fills the card (<see cref="ReadingFit"/>, [S-12808]), so a larger card is a larger date, never a band round it.
/// [S-15804] Each line is held to the language's widest day in the style (WR-15: a running reading never moves): the face is
/// sized and stood by that template, today's text drawn in its box at the widget's alignment, so the date keeps its size
/// and place from one day to the next. [S-20770] What it says and how it stands is the
/// card's form (<see cref="DateForms"/>). Turns over within a minute of midnight.
/// [S-10805] The Thin row, Row and Tile styles draw no face of the date's: its one item on that base (<see cref="DateItem"/>), in
/// the base's own view (<see cref="ItemFace"/>), which lays it out.
/// </summary>
internal sealed partial class DateView : Grid, IWidgetView, IWidgetAligned, IWidgetSizeAware, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    private readonly ReadingFit _fit = new() { Margin = default };

    /// <summary>[S-20770] The lines of the form the card holds, top to bottom, and the page's number before them on a wide card.</summary>
    private readonly List<(DatePart Part, Held Line)> _lines = [];
    private DateForm? _form;
    private bool _bare;
    private DateConfig _config = new();
    private ContentAlign _align = ContentAlign.Center;
    private WidgetArea _area;
    private Ticker? _ticker;
    private IDisposable? _subscription;

    /// <summary>[S-11850] The sample's day; null on the desktop (today).</summary>
    private DateOnly? _frozen;

    private readonly IWidgetHost _host;

    /// <summary>[S-10805] The base styles' item, made the first time one is drawn.</summary>
    private ItemFace? _face;

    public DateView(IWidgetHost host)
    {
        _host = host;
        Children.Add(_fit);
    }

    /// <summary>[S-20768] Transparent, the date's own face is given the card's whole box and stands in all of it (WR-127); an item on a base keeps its base's edges.</summary>
    public ContentInset Inset => OwnsTopEdge ? ContentInset.None : ContentInset.Of(_config);

    public bool OwnsTopEdge => _bare && _config.OnBase is null;

    public void ApplyGround(WidgetGround ground)
    {
        var bare = ground == WidgetGround.Transparent;
        if (bare != _bare)
        {
            _bare = bare;
            Lay();
        }
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _subscription?.Dispose();
        _subscription = ticker.Subscribe(TimeSpan.FromMinutes(1), Render);
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as DateConfig ?? new DateConfig();
        Lay();
    }

    /// <summary>[S-6583] The face at the start, the middle or the end of the card.</summary>
    public void ApplyAlign(ContentAlign align)
    {
        _align = align;
        Lay();
    }

    /// <summary>[S-12833] The card's word on its room: which parts the face keeps in it.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    /// <summary>[S-10805] The item on its base, the base's view laying it out (to the card's edges); the date's own face is hidden.</summary>
    private void LayItem()
    {
        if (_face is null)
        {
            _face = new ItemFace(_host);
            Children.Add(_face);
        }

        _fit.Visibility = Visibility.Collapsed;
        _face.Visibility = Visibility.Visible;
        _face.In(_config);
        if (_area.Width > 0)
        {
            _face.Size(_area);
        }

        Render();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
        _ticker = null;
    }

    /// <summary>[S-11850] Hold the sample day.</summary>
    internal void Freeze(DateOnly day)
    {
        _frozen = day;
        Lay();
    }

    private void OnLanguage(Locale locale) => Lay();

    /// <summary>Build the face for the style at its step, held to the language's widest day; the fit scales it to the card.</summary>
    private void Lay()
    {
        if (_config.OnBase is not null)
        {
            LayItem();
            return;
        }

        _fit.Visibility = Visibility.Visible;
        if (_face is not null)
        {
            _face.Visibility = Visibility.Collapsed;
        }

        // [S-20770] The form the card holds, from its top edge: the face stands over the inset the card gives.
        var locale = Strings.Current;
        var natural = DateLayout.Sizing(_config, locale).Natural;
        var given = _bare ? 0 : FamilySpace.Inset;
        var (width, height) = _area.IsMeasured ? (_area.Width, _area.Height + given) : (natural.Width, natural.Height);
        var plan = DateForms.Fit(_config.Style, locale, width, height, _bare ? FormGrowth.NoInset : FormGrowth.InsetAt, Drawn);
        _fit.Most = plan.Held ? plan.Scale : double.PositiveInfinity;
        _fit.Margin = new Thickness(plan.InsetX, plan.InsetY - given, plan.InsetX, plan.InsetY);
        _fit.Align = _align;
        if (_form != plan.Form)
        {
            _form = plan.Form;
            Compose(plan.Form);
        }

        var align = plan.Form.Lead is null ? _align : ContentAlign.Left;
        foreach (var ((part, line), row) in _lines.Zip(plan.Form.Lead is { } lead ? [lead, .. plan.Form.Rows] : plan.Form.Rows))
        {
            line.Lay(row.Step, DateForms.HeldText(part, locale), align);
        }

        Render();
    }

    /// <summary>[S-20770] The width of <paramref name="text"/> on <paramref name="step"/> as it is drawn, so a form is as large as it is counted.</summary>
    private double Drawn(string text, TypeStep step)
    {
        if (!_widths.TryGetValue((text, step), out var width))
        {
            Family.Step(_probe, step);
            width = Wrapped.Measure(_probe, text, double.PositiveInfinity).Width;
            _widths[(text, step)] = width;
        }

        return width;
    }

    private readonly TextBlock _probe = new();
    private readonly Dictionary<(string, TypeStep), double> _widths = [];

    /// <summary>[S-20770] The parts of <paramref name="form"/>: each line a part of the fit; a number before its words one part with them, on their middle.</summary>
    private void Compose(DateForm form)
    {
        _fit.Parts.Clear();
        _lines.Clear();
        var rows = form.Rows.Select(row => (row.Part, Line: new Held(row.Step, row.Quiet ? ColourRole.TextSecondary : ColourRole.TextPrimary))).ToList();
        if (form.Lead is not { } lead)
        {
            foreach (var row in rows)
            {
                _lines.Add(row);
                _fit.Parts.Add(row.Line.Cell);
            }

            return;
        }

        var number = new Held(lead.Step, ColourRole.TextPrimary);
        _lines.Add((lead.Part, number));
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        foreach (var row in rows)
        {
            _lines.Add(row);
            words.Children.Add(row.Line.Cell);
        }

        _fit.Parts.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = DateForms.Gap, Children = { number.Cell, words } });
    }

    private void Render()
    {
        var locale = Strings.Current;
        var day = _frozen ?? DateOnly.FromDateTime(DateTime.Now);
        if (_config.OnBase is not null)
        {
            _face?.Show(DateItem.Item(locale, day), new ItemDraw([], DateItem.Shape));
            ToolTipService.SetToolTip(this, null);
            return;
        }

        foreach (var (part, line) in _lines)
        {
            line.Shown.Text = DateForms.Text(part, locale, day);
        }

        ToolTipService.SetToolTip(this, DateLayout.Full(locale, day));

        // [S-14201] Another day may ink lower in the same box (a descender): the fit places the face on its ink again,
        // which XAML does not do while its size stays.
        _fit.Refit();
    }

    /// <summary>
    /// [S-15804] A line held to its template (WR-15): today's text drawn over the widest day's, unseen, in one cell as wide as
    /// the wider, so the fit sizes and stands the line by the template whatever day it shows (<see cref="HoldMark"/>: the
    /// layout dump and the gap check judge its sides there, as a clock's held figures).
    /// </summary>
    private sealed class Held
    {
        public Held(TypeStep step, ColourRole role)
        {
            Shown = Family.Text(step, role);
            Template = Family.Text(step, role);
            Template.Opacity = 0;
            Template.IsHitTestVisible = false;
            AutomationProperties.SetAccessibilityView(Template, AccessibilityView.Raw);
            foreach (var text in new[] { Shown, Template })
            {
                text.TextWrapping = TextWrapping.NoWrap;
            }

            Cell = new Grid { Children = { Template, Shown } };
            HoldMark.Mark(Cell);
        }

        /// <summary>Today's text.</summary>
        public TextBlock Shown { get; }

        /// <summary>The widest day's text, unseen: the cell's size and the ink it stands by.</summary>
        public TextBlock Template { get; }

        /// <summary>The part the fit lays.</summary>
        public Grid Cell { get; }

        /// <summary>Its step, its template and where today's text stands in it.</summary>
        public void Lay(TypeStep step, string template, ContentAlign align)
        {
            Family.Step(Shown, step);
            Family.Step(Template, step);
            Template.Text = template;
            var across = Aligned.Horizontal(align);
            var text = Aligned.Text(align);
            foreach (var line in new[] { Shown, Template })
            {
                line.HorizontalAlignment = across;
                line.TextAlignment = text;
            }
        }
    }
}
