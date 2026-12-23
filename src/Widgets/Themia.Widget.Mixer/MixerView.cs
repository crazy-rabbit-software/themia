using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Mixer;
using Glyphs = Themia.App.Shell.Glyphs;
using Themia.Sdk.Parts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-440] [S-19760] Per-application volume, as the Windows volume mixer lists it: one item of the bases per app
/// (<see cref="MixerItems"/>: its icon, its name, its slider and its mute button, [S-2771]) through <see cref="ItemList"/> in the
/// style's base, over the host's audio (<see cref="AudioFeed"/>). No master row and no device name ([S-3251]): the device's own
/// level is the volume widget's.
/// <para>
/// [S-449] The items keep their one size, as many as the card reaches, the rest a scroll away; the playing apps first and the
/// quiet ones under them while rows are left. Nothing playing and no device are the message base ([S-19762]). An item view is
/// shown again in place for whichever app stands in its place, so a slider under the pointer survives every snapshot.
/// </para>
/// </summary>
internal sealed partial class MixerView : Grid, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => MixerModule.Opens;

    private readonly IWidgetHost _host;
    private readonly AudioFeed _feed;
    private readonly ItemList _list;

    /// <summary>[S-20415] The head and the apps beside it; a list of a few apps searches nothing.</summary>
    private readonly HeadFrame _frame = new();

    private MixerConfig _config = new();
    private IWidgetSurface? _surface;
    private WidgetArea _area;
    private AudioSnapshot? _snapshot;
    private Dictionary<string, double> _overrides = new(StringComparer.Ordinal);

    /// <summary>The rows on screen by key: the app's row and whether it is quiet.</summary>
    private Dictionary<string, (MixerRow Row, bool Dimmed)> _shown = new(StringComparer.Ordinal);

    /// <summary>[S-1225] The item under the keyboard cursor (null: none).</summary>
    private string? _cursor;

    /// <summary>[S-1940] Why there is no device to mix (none, the chosen one gone, Core Audio silent), or null while there is.</summary>
    private string? _unavailable;

    private bool _attached;

    // [S-11850] A sample's snapshot stands still; the live feed is not asked again over it.
    private bool _frozen;

    public MixerView(IWidgetHost host)
    {
        _host = host;
        _feed = new AudioFeed(host.Audio, OnSnapshot);
        _list = new ItemList(host)
        {
            CardOpens = () => _surface?.EditMode != true,
            // [S-447] An app's menu: mute or unmute, or back to 100 %; none without a device or in a preview.
            Menu = item => _unavailable is null && !_host.IsPreview && _shown.TryGetValue(item.Id, out var shown)
                ? MixerItems.Menu(shown.Row, () => OnMute(item.Id), () => OnReset(item.Id))
                : MixerItems.NoMenu,
            Lead = (lead, side) => lead.Key is { Length: > 0 } path ? AppIcon(lead, path, side) : null,
            Decorate = LinkItem,
            Redrawing = ForgetItems,
            CursorMoved = PointCursor,
        };
        _frame.Head.Searchable = false;
        _frame.Titled(static () => MixerStr.WidgetsA_Catalog_Mixer_Label.Text());

        // A part of the body, not the frame's own list: its items touch on every ground, so it never hears of it.
        _list.Margin = default;
        _frame.Add(_list);
        _frame.Lists(_list);
        _frame.BodySized = Sized;
        Children.Add(_frame);
    }

    /// <summary>[S-20167] Transparent, the head has no hairline.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        _feed.Preview = surface.IsPreview;
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as MixerConfig ?? new MixerConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _attached = true;
        _links.Join(_surface?.Links);
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        Want();
        Show();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as MixerConfig ?? new MixerConfig();
        _frame.Show(_config.Head);
        if (_attached)
        {
            Want();
            Show();
        }
    }

    public void ApplySize(WidgetArea area)
    {
        Sized(_frame.Size(area));
    }

    /// <summary>The slot beside the head.</summary>
    private void Sized(WidgetArea body)
    {
        var rows = Rows(_area);
        _area = body;
        _list.Size(_area);

        // [S-1228] More rows hold more of the quiet apps.
        if (_attached && Rows(_area) != rows)
        {
            Show();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<WidgetAction> ContextActions => _config.DeviceId is null
        ? _frame.Actions
        : [.. _frame.Actions, new WidgetAction(Glyphs.Speakers, MixerStr.WidgetsB_Mixer_FollowDefault.Text(), () => PickDevice(null))];

    public void Detach()
    {
        _attached = false;
        Strings.Changed -= OnLanguage;
        _frame.Detach();
        _feed.Dispose();
        _links.Leave();
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Show();
    }

    private void Want()
    {
        if (!_frozen)
        {
            _feed.Want(new AudioWant(_config.DeviceId, Sessions: true));
        }
    }

    private void OnSnapshot(AudioSnapshot snapshot)
    {
        if (_attached)
        {
            _snapshot = snapshot;
            Show();
        }
    }

    /// <summary>The rows a card of <paramref name="area"/> holds (a new one's before it is measured).</summary>
    private int Rows(WidgetArea area)
    {
        if (!area.IsMeasured)
        {
            return MixerLayout.NewRows;
        }

        var row = MixerLayout.Sizing(_config).Min.Height;
        return Math.Max(MixerLayout.MinRows, (int)Math.Ceiling(area.Height / Math.Max(1, row)));
    }

    /// <summary>
    /// [S-449] [S-11309] The items: the playing apps, then the quiet ones under them while the card's rows are left; no device or
    /// nothing playing, the message base ([S-19762], [S-1940]).
    /// </summary>
    private void Show()
    {
        if (!_attached || _snapshot is not { } snapshot)
        {
            return;
        }

        _list.Arrangement = _config.Arrangement;
        _unavailable = snapshot.Status switch
        {
            AudioStatus.Ready => null,
            AudioStatus.DeviceMissing => MixerStr.WidgetsB_Mixer_DeviceMissing.Format(("device", AudioRules.DeviceName(_config.DeviceId, snapshot.Devices, _config.DeviceName))),
            AudioStatus.NoDevice => MixerStr.WidgetsB_Mixer_NoDevice.Text(),
            _ => MixerStr.WidgetsB_Mixer_Unavailable.Text(),
        };

        // [S-20415] Rolled up, the head says how many apps are playing.
        _frame.Head.Overview(Glyphs.Mixer, _unavailable is null ? MixerItems.Playing(snapshot.Sessions) : null, static n => MixerStr.Mixer_Head_Playing.Plural(n));
        var shown = new Dictionary<string, (MixerRow Row, bool Dimmed)>(StringComparer.Ordinal);
        if (_unavailable is null)
        {
            var options = new MixerRowOptions(_config.ShowSystemSounds, _config.OnlyActive);
            var grouped = MixerRules.Group(snapshot.Sessions, _config.GroupByApp);
            var main = MixerRules.BuildRows(grouped, options);
            var quiet = MixerRules.QuietRows(grouped, options);

            // [S-446] Keep each dragged level until a snapshot confirms it or its row is gone.
            _overrides = MixerRules.ReconcileOverrides(_overrides, [.. main, .. quiet]);
            main = MixerRules.ApplyOverrides(main, _overrides);
            quiet = MixerRules.ApplyOverrides(quiet, _overrides);

            foreach (var row in main)
            {
                shown[row.Key] = (row, !row.Active && !row.IsSystem);
            }

            // [S-1228] The quiet rows only while the card has rows left under the playing ones.
            foreach (var row in quiet.Take(MixerLayout.Quiet(Rows(_area), main.Count, quiet.Count)))
            {
                shown[row.Key] = (row, true);
            }
        }
        else
        {
            _overrides.Clear();
        }

        _shown = shown;
        if (shown.Count == 0)
        {
            _list.ShowState(MixerItems.State(_unavailable));
            return;
        }

        var icons = PartRules.Shows(_config, MixerPart.Icons);
        _list.Show([.. shown.Values.Select(s => MixerItems.Item(s.Row, s.Dimmed, icons, () => OnMute(s.Row.Key), v => OnLevel(s.Row.Key, MixerRules.ClampLevel(v / 100)), h => OnHeld(s.Row.Key, h)))], MixerItems.Draw);
    }

    /// <summary>
    /// [S-441] The app's own icon at the slot's side over its glyph, the glyph standing until the icon is extracted
    /// (<see cref="AppIconLead"/>; a packaged app's logo per theme, [S-3965]).
    /// </summary>
    private static Grid AppIcon(ItemLead lead, string path, double side)
    {
        var fallback = Family.Glyph(lead.Glyph, Math.Min(side, FamilyShape.IconLarge), lead.Role);
        var holder = new Grid { Width = side, Height = side };
        var icon = new AppIconLead(fallback, () => holder, () => (int)Math.Ceiling(side * Math.Max(1, holder.XamlRoot?.RasterizationScale ?? 2)));
        icon.Image.Width = side;
        icon.Image.Height = side;
        holder.Children.Add(fallback);
        holder.Children.Add(icon.Image);
        holder.ActualThemeChanged += (_, _) => icon.ThemeChanged();
        icon.Show(path);
        return holder;
    }

    // ---- following the default ([S-1222]) ----------------------------------------------------

    /// <summary>
    /// [S-1614] A pick makes the device Windows' default and the mixer keeps following the default;
    /// when Windows refuses, the mixer binds to the device and a notice says why ([S-1616], [S-880]).
    /// Null picks "Follow the default output".
    /// </summary>
    private async void PickDevice(AudioDevice? device)
    {
        if (_surface is not { IsPreview: false } surface)
        {
            return;
        }

        try
        {
            if (await _feed.PickAsync(device, _config.DeviceId, _config.DeviceName, _snapshot?.DefaultId) is not { } after || !_attached)
            {
                return;
            }

            _config.DeviceId = after.DeviceId;
            _config.DeviceName = after.DeviceName;
            _overrides.Clear();
            surface.RequestSave();
            Want();
            Show();

            if (after.Notice is { } notice)
            {
                // [S-1616]/[S-880] Said once, as a notice: the widget is bound now, nothing to answer.
                Themia.App.Services.Notices.Warning(MixerStr.WidgetsB_Mixer_DefaultNotChanged.Text(), notice);
            }
        }
        catch (Exception ex)
        {
            Themia.Core.Diagnostics.Log.Error("audio", "the mixer could not change its device", ex);
        }
    }

    // ---- writes -------------------------------------------------------------------------------

    /// <summary>[S-19740] A thumb taken or let go; let go, the items show what Windows holds now (a dragged level stays until confirmed).</summary>
    private void OnHeld(string key, bool held)
    {
        // A held thumb is the base's to keep still; let go, the item catches up.
        if (!held && _shown.ContainsKey(key))
        {
            Show();
        }
    }

    /// <summary>[S-446] The user moved a slider: hold the value on screen and queue the write.</summary>
    private void OnLevel(string key, double level)
    {
        if (_unavailable is not null || !_shown.TryGetValue(key, out var shown))
        {
            return;
        }

        _overrides[key] = level;

        // [S-447] A muted row dragged above zero unmutes, as the volume widget and the flyout do — a slider that moves
        // but stays silent reads as broken.
        if (shown.Row.Muted && level > 0)
        {
            _feed.SetMute(key, false);
        }

        _feed.SetLevel(key, level);

        // The value follows the hand; the held thumb is never moved by it.
        Show();
    }

    private void OnMute(string key)
    {
        if (_unavailable is null && _shown.TryGetValue(key, out var shown))
        {
            _feed.SetMute(key, !shown.Row.Muted);
        }
    }

    private void OnReset(string key)
    {
        if (_unavailable is not null || !_shown.TryGetValue(key, out var shown))
        {
            return;
        }

        _overrides[key] = 1;

        if (shown.Row.Muted)
        {
            _feed.SetMute(key, false);
        }

        _feed.SetLevel(key, 1);
        Show();
    }

    // ---- keys ([S-1225]) ------------------------------------------------------------------------

    /// <summary>
    /// [S-1225] The kit's keys (Up/Down move, Space mutes, the Menu key opens the row's menu, Escape lets go); with a row
    /// focused, Left/Right, Page Up/Down and +/- step its level and M mutes it.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        // [S-1940] The message base takes no key: there is nothing to set.
        if (_unavailable is not null || _frame.TakesNoKeys)
        {
            return false;
        }

        var items = _list.Items;
        var index = _cursor is null ? -1 : items.ToList().FindIndex(i => i.Id == _cursor);
        if (index >= 0 && _shown.TryGetValue(items[index].Id, out var shown))
        {
            var action = AudioRules.MixerKey(key, index, items.Count);
            switch (action.Kind)
            {
                case AudioKeyKind.Step:
                    OnLevel(shown.Row.Key, AudioRules.Step(shown.Row.Muted ? 0 : shown.Row.Level, action.Delta));
                    return true;

                case AudioKeyKind.ToggleMute when key == WidgetKey.Mute:
                    OnMute(shown.Row.Key);
                    return true;
            }
        }

        return _list.HandleKey(key);
    }
}
