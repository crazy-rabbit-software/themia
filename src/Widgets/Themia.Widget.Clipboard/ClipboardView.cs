using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Lists;
using Themia.Widget.Clipboard;

namespace Themia.App.Widgets;

/// <summary>
/// What has been copied recently, most recent first, as a kit list ([S-7074]) shaped by <see cref="ClipboardSpec"/>. A
/// click on a row puts it back on the clipboard ([S-7075]).
/// <para>
/// This is the most sensitive widget in the app, and the design is mostly a list of things it does
/// not do. It reads <b>text only</b> — a copied file or image is never looked at. It keeps a
/// bounded history <b>in memory for the session</b> and writes nothing to disk, so closing the app
/// is the end of it; there is no persistence setting, because a clipboard history that survives a
/// restart is a credentials file nobody meant to create. Entries are <b>displayed, never
/// executed</b>: no row here is a launch target, whatever it contains — a link is labelled as a
/// link, never opened.
/// </para>
/// <para>
/// [S-1458] The history is the app's one (<see cref="IWidgetHost.ClipboardHistory"/>), kept while any view
/// holds a Clipboard widget, fed by the host's clipboard listener (a message-only window with
/// <c>AddClipboardFormatListener</c>, never a poll). Clear history is the card menu's line ([S-12481]).
/// </para>
/// </summary>
internal sealed partial class ClipboardView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetSizeAware, IWidgetContextActions, IWidgetGrounds
{
    private readonly IWidgetHost _host;
    private readonly KitBinding _binding;
    private readonly HistorySource _source;

    /// <summary>[S-20430] The head (its title, the search over the entries) and the list beside it.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>[S-22110] What the widget says where its card is too small for a list.</summary>
    private readonly ListFaceView _small = new();

    private ClipboardConfig _config = new();
    private IWidgetSurface? _surface;
    private bool _attached;

    public ClipboardView(IWidgetHost host)
    {
        _host = host;
        _source = new HistorySource(() => _config);
        var kit = new ItemKit(host, (item, now) => ClipboardSpec.Base(item, Themia.Sdk.Items.ItemDensities.Drawn(_config), (_config.Shows & KitShow.When) != 0, now), () => Themia.Sdk.Items.ItemDensities.Drawn(_config))
        {
            CanOpen = () => _surface is not { EditMode: true } && !host.IsPreview,
            Flow = Themia.Sdk.Items.ItemFlow.One,
            OwnLeads = true,
        };
        kit.List.Lead = (lead, side) => Marker(lead.Key, side);
        kit.List.GroundsChanged += () => GroundsChanged?.Invoke();
        _binding = new KitBinding(host, ClipboardSpec.Spec, kit, item => ClipboardSpec.Actions(_source.TextOf(item.Id)), Run);

        _frame.Head.Searched += query => _binding.Query = query;
        _frame.Head.PickFirst = () => kit.List.Point(0);
        _frame.Titled(static () => ClipboardStr.WidgetsA_Catalog_Clipboard_Label.Text());
        _frame.BodySized = _binding.Size;
        _frame.Over(kit.List);
        _frame.SmallFace(_small, static size => !HeadForms.HoldsRow(size.Width, size.Height), size => HeadForms.IsSmallList(size.Width, size.Height, _frame.ListLeast));
        _frame.Message(_binding.State);
        Children.Add(_frame);

        // [S-20430] Rolled up, the head says how many entries it keeps, whatever the search finds; never a word of one.
        _binding.Drawn += () =>
        {
            _frame.Head.Overview(ClipboardModule.Glyph, _binding.Last.Items.Count, static n => ClipboardStr.Clipboard_Head_Entries.Plural(n));
            var items = _binding.Last.Items;

            // [S-22105] The title bar says how many there are, whatever the search finds.
            _frame.Head.CountPhrase(items.Count > 0 ? Themia.Sdk.Items.ItemFact.Of(ClipboardStr.Clipboard_Head_Entries.Plural(items.Count)) : null);
            var lead = items.Count == 0 ? null : items[0].Lead.Value;
            _small.Show(
                ClipboardSpec.Face(Strings.Current, items, _binding.Clock(), Themia.Sdk.Items.ItemDensities.Drawn(_config), (_config.Shows & KitShow.When) != 0, ClipboardModule.Glyph),
                size => Marker(lead, size),
                lead);
        };
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _binding.Status.Place(this);
    }

    /// <summary>[S-1500] [S-12481] The head's own, and Clear history while there is something to clear.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => _attached && _source.Count > 0 ? [.. _frame.Actions, new WidgetAction(Glyphs.Delete, ClipboardStr.Clipboard_ClearHistory.Text(), () => _ = ConfirmClearAsync(), MenuSection.Remove)] : _frame.Actions;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <inheritdoc />
    public event Action? GroundsChanged;

    /// <summary>[S-16640] While they stand apart, every entry's box (under the head).</summary>
    public IReadOnlyList<Themia.Core.Geometry.DipRect>? Grounds => _frame.Grounds(_binding.List.Grounds);

    /// <summary>[S-20054] Transparent, its items stand apart as cards of their own.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ClipboardConfig ?? new ClipboardConfig();
        _attached = true;
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        _frame.Show(_config.Head);

        // [S-1458] The app's one history, shared by every Clipboard widget on every view. [S-1443] Never for a preview (a
        // debug render): a render's PNG must not carry whatever happens to be on the user's clipboard.
        _source.Start(_surface?.IsPreview == true ? null : _host.ClipboardHistory, _surface?.IsPreview == true);

        // The tick fetches nothing: it keeps the ages ("4m", "2h") honest, the one thing here that goes stale on its own.
        _binding.Attach(ticker, _source, _config, _config.TickInterval);
    }

    /// <summary>
    /// A lower capacity shows fewer entries at once; the shared history drops what no Clipboard widget keeps any more
    /// when the state saves the setting ([S-1458]): a shorter history is the one setting that actually reduces exposure.
    /// </summary>
    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ClipboardConfig ?? new ClipboardConfig();
        _frame.Show(_config.Head);
        if (_attached)
        {
            _binding.Apply(_source, _config, _config.TickInterval, show: false);
        }
    }

    public void ApplySize(WidgetArea area)
    {
        // [S-22722] A small card's bar says how many there are, not how to find one.
        _frame.Head.Searchable = !area.IsMeasured || HeadForms.HasSearch(area.Width);
        _binding.Size(_frame.Size(area));
    }

    private void OnLanguage(Locale locale) => _frame.Relabel();

    public bool HandleKey(WidgetKey key) => !_frame.TakesNoKeys && _binding.HandleKey(key);

    public void Detach()
    {
        _attached = false;
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _binding.Dispose();
        _source.Stop();
    }

    /// <summary>[S-1444] Remove: the history raises the change, and every Clipboard widget redraws from it.</summary>
    private void Run(KitItem item, KitAction action)
    {
        if (action.Id == ClipboardSpec.RemoveId && _source.TextOf(item.Id) is { } text)
        {
            _source.Remove(text);
        }
    }

    /// <summary>[S-22106] A colour entry's swatch: a disc of the user's own colour (a data colour, [S-6705]); null for any other entry.</summary>
    private static Border? Marker(string? key, double size)
        => key?.StartsWith(ClipboardSpec.ColourLead, StringComparison.Ordinal) == true
            ? new Border
            {
                Width = size,
                Height = size,
                CornerRadius = Family.Round(size, size),

                // The user's own colour, which is the content here, not a design choice.
                Background = Family.Data(key[ClipboardSpec.ColourLead.Length..]),
            }
            : null;

    private async Task ConfirmClearAsync()
    {
        if (!_attached || _source.Count == 0)
        {
            return;
        }

        if (await AskToClearAsync().ConfigureAwait(true) && _attached)
        {
            // Every Clipboard widget shows the one history, so all of them are cleared.
            _source.Clear();
        }
    }

    /// <summary>[S-1500] The widgets' one confirmation, beside the widget.</summary>
    private Task<bool> AskToClearAsync() => ConfirmDialog.AskAsync(
        this,
        ClipboardStr.WidgetsA_Clipboard_ClearConfirm_Title.Text(),
        Str.Common_Clear.Text(),
        ClipboardStr.WidgetsA_Clipboard_ClearConfirm_Body.Text());

    /// <summary>
    /// [S-1458] The shared history as a kit source: its newest entries, as many as this widget keeps; nothing copied yet
    /// is the spec's empty sentence, a listener that never started the state's problem ([S-6714]: they need very
    /// different things).
    /// </summary>
    private sealed class HistorySource(Func<ClipboardConfig> config) : IKitSource
    {
        private IClipboardHistory? _history;
        private bool _preview;

        /// <summary>[S-11850] The sample's fixed entries in place of the history ([S-1917]); never the user's clipboard.</summary>
        private IReadOnlyList<ClipboardEntry>? _sample;

        public event Action? Changed;

        public bool Busy => false;

        public int Count => Entries.Count;

        private IReadOnlyList<ClipboardEntry> Entries
        {
            get
            {
                var all = _sample ?? _history?.Entries ?? [];
                var kept = config().EffectiveCapacity;
                return all.Count <= kept ? all : [.. all.Take(kept)];
            }
        }

        public void Start(IClipboardHistory? history, bool preview)
        {
            _preview = preview;
            if (_history is null && history is not null)
            {
                _history = history;
                _history.Changed += OnChanged;
            }
        }

        public void Stop()
        {
            if (_history is not null)
            {
                _history.Changed -= OnChanged;
                _history = null;
            }
        }

        public void Show(bool refresh)
        {
            // ignore: the history follows the listener; there is nothing to ask again.
        }

        public KitRead Read()
        {
            var entries = Entries;
            var locale = Strings.Current;
            if (entries.Count == 0 && !_preview && _sample is null && _history?.Listening != true)
            {
                return new KitRead([], [], Stated: new KitStated(ClipboardStr.WidgetsA_Clipboard_NoListener.Text(locale)));
            }

            return new KitRead([.. entries.Select(entry => ClipboardSpec.Item(entry, locale, Themia.Sdk.Items.ItemDensities.Drawn(config())))], [new KitOutcome(null, FetchStatus.Ok)]);
        }

        /// <summary>The text of the entry shown under <paramref name="id"/>, or null for one no longer held.</summary>
        public string? TextOf(string id)
        {
            foreach (var entry in Entries)
            {
                if (ClipboardSpec.Id(entry.Text) == id)
                {
                    return entry.Text;
                }
            }

            return null;
        }

        public void Remove(string text)
        {
            if (_sample is null)
            {
                _history?.Remove(text);
            }
        }

        public void Clear()
        {
            if (_sample is null)
            {
                _history?.Clear();
            }
        }

        public void HoldForPreview(IReadOnlyList<ClipboardEntry> sample)
        {
            _sample = sample;
            Changed?.Invoke();
        }

        private void OnChanged() => Changed?.Invoke();
    }
}
