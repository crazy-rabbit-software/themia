using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;

namespace Themia.Core.Storage;

/// <summary>
/// Exporting the whole settings document to a file and importing one back. [S-494..S-498]
/// <para>
/// The file is the state document itself, byte for byte what <c>state.json</c> holds, so there is
/// one format and one reader: an import goes through <see cref="StateDocument.Parse"/>, the same
/// trust boundary the app's own file crosses at startup. A file that would be refused at startup is
/// refused here, before it can replace anything.
/// </para>
/// </summary>
public static class SettingsTransfer
{
    private const string Scope = "transfer";

    /// <summary>The document as it is exported: the same JSON the store writes.</summary>
    public static string Serialize(AppState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return JsonSerializer.Serialize(state, StateJson.AppState);
    }

    /// <summary>
    /// [S-494] Write a document to <paramref name="path"/>, atomically: a sibling temp file moved
    /// over the target, so an export interrupted half way never leaves a truncated file that a later
    /// import would refuse. Returns null on success, otherwise what went wrong in the user's words.
    /// </summary>
    public static string? WriteFile(AppState state, string path)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var temp = path + ".tmp";
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllText(temp, Serialize(state));
            AtomicFile.Replace(temp, path);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            Log.Error(Scope, $"could not write settings to {path}", ex);

            try
            {
                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }
            }
            catch (IOException cleanup)
            {
                Log.Warn(Scope, "could not remove the temp settings file", cleanup);
            }
            catch (UnauthorizedAccessException cleanup)
            {
                Log.Warn(Scope, "could not remove the temp settings file", cleanup);
            }

            return ex is UnauthorizedAccessException
                ? Str.Shell_Transfer_NotAllowed.Text()
                : Str.Shell_Transfer_WriteFailed.Format(("reason", ex.Message));
        }
    }

    /// <summary>
    /// [S-495] Read a file the user picked to import. A missing or unreadable file and a document the
    /// store would refuse both come back as a refusal with a reason; nothing is ever half-read.
    /// </summary>
    /// <param name="places">[S-24711] Where a file of Themia 1 finds and puts what is not settings; null: only what the file itself holds.</param>
    public static ParseResult ReadFile(string path, ThemiaOnePlaces? places = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (FileNotFoundException ex)
        {
            return ParseResult.Refused(ParseRefusal.Unreadable, Str.Shell_Transfer_Gone.Text(), ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ParseResult.Refused(ParseRefusal.Unreadable, Str.Shell_Transfer_ReadFailed.Format(("reason", ex.Message)), ex);
        }

        return Read(json, path, places);
    }

    /// <summary>
    /// [S-495] The content half of <see cref="ReadFile"/>: a document the store would refuse is
    /// refused, and so is one with no views in it.
    /// <para>
    /// The store repairs a document with no views by seeding an empty one, which is right for the
    /// app's own file — a half-valid layout is still the user's layout — and wrong for an import:
    /// any JSON object at all, another app's config included, would be accepted as "settings with
    /// one blank view" and replace every view the user has.
    /// </para>
    /// </summary>
    public static ParseResult Read(string json, string source, ThemiaOnePlaces? places = null)
    {
        if (ReadThemiaOne(json, places) is { } old)
        {
            return old;
        }

        if (!string.IsNullOrWhiteSpace(json) && !HasViews(json))
        {
            Log.Warn(Scope, $"refused an import from {source}: no views in it");
            return ParseResult.Refused(ParseRefusal.NotState, Explain(ParseRefusal.NotState));
        }

        var parsed = StateDocument.Parse(json);
        if (parsed.State is null)
        {
            Log.Warn(Scope, $"refused an import from {source}: {parsed.Problem}");
            return ParseResult.Refused(parsed.Refusal, Explain(parsed.Refusal), parsed.Error);
        }

        return parsed;
    }

    /// <summary>[S-24711] A settings file Themia 1 exported, through the same gate as any other once it has this build's shape; null for any other file.</summary>
    private static ParseResult? ReadThemiaOne(string json, ThemiaOnePlaces? places)
    {
        JsonNode? document;
        try
        {
            document = string.IsNullOrWhiteSpace(json) ? null : JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            // ignore: not JSON at all; the store's own parse says so in its own words
            return null;
        }

        if (!ThemiaOneImport.Is(document))
        {
            return null;
        }

        var (current, data, notes) = ThemiaOneImport.Convert(document!.AsObject(), places);
        if (current["views"] is not JsonArray { Count: > 0 })
        {
            Log.Warn(Scope, "refused a Themia 1 file: no view in it can be read");
            return ParseResult.Refused(ParseRefusal.NotState, Explain(ParseRefusal.NotState));
        }

        var parsed = StateDocument.Parse(current.ToJsonString());
        return parsed.State is null
            ? ParseResult.Refused(parsed.Refusal, Explain(parsed.Refusal), parsed.Error)
            : parsed with { FromThemiaOne = data, Repairs = [.. notes, .. parsed.Repairs] };
    }

    /// <summary>Whether the document's top level carries a non-empty <c>views</c> array.</summary>
    private static bool HasViews(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("views", out var views)
                && views.ValueKind == JsonValueKind.Array
                && views.GetArrayLength() > 0;
        }
        catch (JsonException)
        {
            // ignore: not JSON at all; the store's own parse says so in its own words
            return true;
        }
    }

    /// <summary>The store's reason, said the way the import dialog says it.</summary>
    public static string Explain(ParseRefusal refusal) => Explain(Strings.Current, refusal);

    /// <summary><see cref="Explain(ParseRefusal)"/> in <paramref name="locale"/>.</summary>
    public static string Explain(Locale locale, ParseRefusal refusal) => Strings.Get(locale, refusal switch
    {
        ParseRefusal.Empty => Str.Shell_Transfer_Empty,
        ParseRefusal.NotJson => Str.Shell_Transfer_NotJson,
        ParseRefusal.NotState => Str.Shell_Transfer_NotState,
        ParseRefusal.NewerSchema => Str.Shell_Transfer_Newer,
        _ => Str.Shell_Transfer_Unrecognised,
    });

    /// <summary>
    /// [S-498] Replace <paramref name="target"/>'s contents with <paramref name="incoming"/>'s, in
    /// place, so everything holding the live state sees the new one: every stored property, the
    /// desktop layer's memory (<see cref="AppState.Desktop"/>) with the views it belongs to.
    /// <para>
    /// Start with Windows is the exception: it is a fact about this PC's registry rather than a
    /// preference, and importing another machine's answer would leave the setting saying something
    /// the registry does not. [S-24970] What a double-click on the desktop opens is this PC's too: a file never brings a program
    /// to be started, nor what it is started with.
    /// </para>
    /// </summary>
    public static void Apply(AppState target, AppState incoming)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(incoming);

        var now = target.Preferences;
        var (runAtStartup, does, opens, with) = (now.RunAtStartup, now.DesktopDoubleClick, now.DesktopOpens, now.DesktopOpensWith);
        target.CopyFrom(incoming);
        target.Preferences.RunAtStartup = runAtStartup;
        (target.Preferences.DesktopOpens, target.Preferences.DesktopOpensWith) = (opens, with);
        if (target.Preferences.DesktopDoubleClick == DesktopDoubleClick.Open)
        {
            target.Preferences.DesktopDoubleClick = does;
        }
    }

    /// <summary>
    /// [S-496] Say what an import would change, before it does: a line in the user's words per thing that would be
    /// different, none when the file matches.
    /// <para>
    /// Views are matched by id, then by name: a file exported from this install keeps its ids, and
    /// one from another PC has its own, where the name is the only thing the two have in common.
    /// Widgets are matched by id within a matched view and compared as their serialised form, so
    /// any difference at all — position, size, a setting — counts as a change.
    /// </para>
    /// </summary>
    public static IReadOnlyList<string> Compare(AppState current, AppState incoming) => Compare(Strings.Current, current, incoming);

    /// <summary>The same preview, worded in <paramref name="locale"/>.</summary>
    public static IReadOnlyList<string> Compare(Locale locale, AppState current, AppState incoming)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(incoming);

        var changes = new List<string>();
        CompareViews(locale, current, incoming, changes);
        CompareDesign(locale, current.Design, incoming.Design, changes);
        ComparePreferences(locale, current.Preferences, incoming.Preferences, changes);

        return changes;
    }

    private static void CompareViews(Locale locale, AppState current, AppState incoming, List<string> changes)
    {
        var unmatched = new List<ViewState>(current.Views);
        var pairs = new List<(ViewState Old, ViewState New)>();
        var added = new List<ViewState>();

        // Ids first across the board, then names for what is left, so a renamed view in a file
        // from this install is a rename rather than a removal and an unrelated addition.
        var pending = new List<ViewState>();
        foreach (var view in incoming.Views)
        {
            var match = unmatched.Find(v => string.Equals(v.Id, view.Id, StringComparison.Ordinal));
            if (match is null)
            {
                pending.Add(view);
                continue;
            }

            unmatched.Remove(match);
            pairs.Add((match, view));
        }

        foreach (var view in pending)
        {
            var match = unmatched.Find(v => string.Equals(v.Name.Trim(), view.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                added.Add(view);
                continue;
            }

            unmatched.Remove(match);
            pairs.Add((match, view));
        }

        foreach (var (old, @new) in pairs)
        {
            if (!string.Equals(old.Name, @new.Name, StringComparison.Ordinal))
            {
                changes.Add(Strings.Format(locale, Str.Shell_Transfer_Renames, ("old", old.Name), ("new", @new.Name)));
            }

            var detail = CompareWidgets(locale, old, @new);
            if (detail is not null)
            {
                changes.Add(Strings.Format(locale, Str.Shell_Transfer_ViewDetail, ("name", @new.Name), ("detail", detail)));
            }
        }

        foreach (var view in added)
        {
            changes.Add(Strings.Plural(locale, Str.Shell_Transfer_AddsView, view.Widgets.Count, ("name", view.Name)));
        }

        foreach (var view in unmatched)
        {
            changes.Add(view.Widgets.Count == 0
                ? Strings.Format(locale, Str.Shell_Transfer_RemovesView, ("name", view.Name))
                : Strings.Plural(locale, Str.Shell_Transfer_RemovesViewWidgets, view.Widgets.Count, ("name", view.Name)));
        }
    }

    /// <summary>Added, removed and changed widgets between two versions of one view, or null when equal.</summary>
    private static string? CompareWidgets(Locale locale, ViewState old, ViewState @new)
    {
        var before = old.Widgets.ToDictionary(w => w.Id, StringComparer.Ordinal);
        var addedCount = 0;
        var changedCount = 0;

        foreach (var widget in @new.Widgets)
        {
            if (!before.Remove(widget.Id, out var previous))
            {
                addedCount++;
                continue;
            }

            if (!string.Equals(Fingerprint(old, previous), Fingerprint(@new, widget), StringComparison.Ordinal))
            {
                changedCount++;
            }
        }

        var removedCount = before.Count;

        var parts = new List<string>(3);
        if (addedCount > 0)
        {
            parts.Add(Strings.Plural(locale, Str.Shell_Transfer_WidgetsAdded, addedCount));
        }

        if (removedCount > 0)
        {
            parts.Add(Strings.Plural(locale, Str.Shell_Transfer_WidgetsRemoved, removedCount));
        }

        if (changedCount > 0)
        {
            parts.Add(Strings.Plural(locale, Str.Shell_Transfer_WidgetsChanged, changedCount));
        }

        return parts.Count == 0 ? null : string.Join(Strings.Get(locale, Str.Shell_Transfer_ListSeparator), parts);
    }

    /// <summary>A widget whole: its shared part and its box in its view's arrangement.</summary>
    private static string Fingerprint(ViewState view, ViewWidget widget)
        => JsonSerializer.Serialize(widget, StateJson.ViewWidget)
            + (view.Design.Find(widget.Id) is { } placed ? JsonSerializer.Serialize(placed, StateJson.WidgetInstance) : string.Empty);

    private static void CompareDesign(Locale locale, DesignState old, DesignState @new, List<string> changes)
    {
        void Line<T>(Str label, T before, T after, Func<T, string> say)
        {
            if (!EqualityComparer<T>.Default.Equals(before, after))
            {
                changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                    ("label", Strings.Get(locale, label)), ("before", say(before)), ("after", say(after))));
            }
        }

        string Colour(ColourPair pair) => Said(pair, ground: false);
        string Said(ColourPair pair, bool ground) => !pair.IsSet ? Strings.Get(locale, Str.Shell_Transfer_ThemeColour)
            : string.Equals(pair.Shared(dark: false), pair.Shared(dark: true), StringComparison.OrdinalIgnoreCase) ? pair.Shared(dark: true)
            : Strings.Format(locale, Str.Shell_Transfer_LightDark, ("light", ground ? pair.Ground(dark: false) : pair.In(dark: false)), ("dark", ground ? pair.Ground(dark: true) : pair.In(dark: true)));
        string Px(double value) => Strings.Format(locale, Str.Shell_Transfer_Px, ("value", LocaleFormat.Number(locale, value, value % 1 == 0 ? 0 : 1)));
        string Percent(double value) => LocaleFormat.Percent(locale, Math.Round(value * 100));
        string Ms(double ms) => Strings.Format(locale, Str.Shell_Transfer_Ms, ("value", LocaleFormat.Integer(locale, (long)Math.Round(ms))));
        string Font(string family) => family == "system" ? Strings.Get(locale, Str.Common_Windows) : family;
        string OnOff(bool on) => Strings.Get(locale, on ? Str.Toggle_On : Str.Toggle_Off);

        // [S-6560] A fill choice in words: the theme's, transparent, or its colour and opacity.
        string Fill(FillChoice fill) => fill.Kind switch
        {
            FillKind.Transparent => Strings.Get(locale, Str.Shell_Fill_Transparent),
            FillKind.Colour => Strings.Format(locale, Str.Shell_Fill_WithOpacity, ("colour", Said(fill.Colours, ground: true)), ("percent", Percent(fill.Opacity))),
            _ => Strings.Get(locale, Str.Shell_Transfer_ThemeColour),
        };

        // [S-25015] The icons' tone in words: none, or its colour and how strong it is.
        string Tint(FillChoice tint) => tint.Kind == FillKind.Colour ? Fill(tint) : Strings.Get(locale, Str.Settings_Style_None);
        string Theme(AppTheme theme) => Strings.Get(locale, theme switch
        {
            AppTheme.Light => Str.Settings_Theme_Light,
            AppTheme.Dark => Str.Settings_Theme_Dark,
            _ => Str.Settings_Theme_System,
        });
        string Border(WidgetBorderStyle style) => Strings.Get(locale, style switch
        {
            WidgetBorderStyle.Solid => Str.Settings_Style_Solid,
            WidgetBorderStyle.Dashed => Str.Settings_Style_Dashed,
            WidgetBorderStyle.Dotted => Str.Settings_Style_Dotted,
            _ => Str.Settings_Style_None,
        });
        string Intro(IntroAnimation animation) => Strings.Get(locale, animation switch
        {
            IntroAnimation.Fade => Str.Settings_Style_StartupAnim_Fade,
            IntroAnimation.Scale => Str.Settings_Style_StartupAnim_Scale,
            IntroAnimation.Slide => Str.Shell_Motion_Slide,
            IntroAnimation.Sides => Str.Shell_Motion_Sides,
            IntroAnimation.TopBottom => Str.Shell_Motion_TopBottom,
            IntroAnimation.Flip => Str.Settings_Style_StartupAnim_Flip,
            IntroAnimation.Blur => Str.Settings_Style_StartupAnim_Blur,
            IntroAnimation.Hyperspace => Str.Settings_Style_StartupAnim_Hyperspace,
            IntroAnimation.Hacker => Str.Settings_Style_StartupAnim_Hacker,
            _ => Str.Settings_Style_StartupAnim_None,
        });

        Line(Str.Settings_Theme_Label, old.Theme, @new.Theme, Theme);
        Line(Str.Shell_Transfer_Accent, old.AccentColours, @new.AccentColours, Colour);
        Line(Str.Settings_Style_WidgetBg_Label, Fill(old.Background), Fill(@new.Background), text => text);
        Line(Str.Shell_Appearance_BlurBehind, old.BlurBehind, @new.BlurBehind, OnOff);
        Line(Str.SettingsPages_Appearance_Material, old.Material, @new.Material, material => Strings.Get(locale, material == CardMaterial.LiquidGlass
            ? Str.Settings_Style_Preset_Name_LiquidGlass
            : Str.SettingsPages_Appearance_Plain));
        Line(Str.Shell_Items_Background, Fill(old.ItemBackground), Fill(@new.ItemBackground), text => text);
        Line(Str.Shell_Items_Text, old.ItemTextColours, @new.ItemTextColours, Colour);
        Line(Str.IconTint_Label, Tint(old.IconTint), Tint(@new.IconTint), text => text);
        Line(Str.Settings_Style_CornerRadius_Label, old.CornerRadiusPx, @new.CornerRadiusPx, Px);
        Line(Str.Settings_Style_Border, old.BorderStyle, @new.BorderStyle, Border);
        Line(Str.Settings_Style_BorderWidth_Label, old.BorderWidthPx, @new.BorderWidthPx, Px);
        Line(Str.Shell_Appearance_BorderColour, old.BorderColours, @new.BorderColours, Colour);
        Line(Str.SettingsPages_Appearance_BorderStrength, old.BorderOpacity, @new.BorderOpacity, Percent);
        Line(Str.Settings_Font_FamilyLabel, old.FontFamily, @new.FontFamily, Font);
        Line(Str.Shell_Appearance_TextSize, old.FontScale, @new.FontScale, Percent);
        Line(Str.FadeUnused_Label, old.FadeUnused, @new.FadeUnused, OnOff);
        Line(Str.FadeUnused_After, old.FadeAfterSeconds, @new.FadeAfterSeconds, s => Ms(s * 1000));
        Line(Str.FadeUnused_Strength, old.FadeStrength, @new.FadeStrength, Percent);
        Line(Str.Shell_Motion_Animations, old.Animations, @new.Animations, OnOff);
        Line(Str.Shell_Motion_SmoothGraphs, old.SmoothGraphs, @new.SmoothGraphs, OnOff);
        Line(Str.Shell_Motion_Startup, old.IntroAnimation, @new.IntroAnimation, Intro);
        Line(Str.Shell_Transfer_StartupLength, old.IntroAnimationMs, @new.IntroAnimationMs, Ms);
        Line(Str.Shell_Motion_Transition, old.TransitionAnimation, @new.TransitionAnimation, Intro);
        Line(Str.Shell_Transfer_TransitionLength, old.TransitionAnimationMs, @new.TransitionAnimationMs, Ms);
        Line(Str.Shell_Motion_Unlock, old.UnlockAnimation, @new.UnlockAnimation, Intro);
        Line(Str.Shell_Transfer_UnlockLength, old.UnlockAnimationMs, @new.UnlockAnimationMs, Ms);
    }

    private static void ComparePreferences(Locale locale, AppPreferences old, AppPreferences @new, List<string> changes)
    {
        string OnOff(bool on) => Strings.Get(locale, on ? Str.Toggle_On : Str.Toggle_Off);

        void Toggle(Str label, bool before, bool after)
        {
            if (before != after)
            {
                changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                    ("label", Strings.Get(locale, label)), ("before", OnOff(before)), ("after", OnOff(after))));
            }
        }

        if (old.Language != @new.Language)
        {
            changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                ("label", Strings.Get(locale, Str.Settings_Language_Label)),
                ("before", old.Language.ToString()),
                ("after", @new.Language.ToString())));
        }

        if (old.OpenItems != @new.OpenItems)
        {
            changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                ("label", Strings.Get(locale, Str.Items_OpenWith)), ("before", old.OpenItems.ToString()), ("after", @new.OpenItems.ToString())));
        }

        if (old.PeekKey != @new.PeekKey)
        {
            string Key(PeekKey key) => PeekKeys.Chord(key) is { } chord ? KeyChordText.Format(chord, locale) : Strings.Get(locale, Str.Toggle_Off);
            changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                ("label", Strings.Get(locale, Str.Peek_Key)), ("before", Key(old.PeekKey)), ("after", Key(@new.PeekKey))));
        }

        // [S-24970] One that opens something is not taken over (Apply).
        if (old.DesktopDoubleClick != @new.DesktopDoubleClick && @new.DesktopDoubleClick != DesktopDoubleClick.Open)
        {
            changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                ("label", Strings.Get(locale, Str.Desktop_Click_Empty)), ("before", old.DesktopDoubleClick.ToString()), ("after", @new.DesktopDoubleClick.ToString())));
        }

        Toggle(Str.Shell_Settings_General_GameMode, old.GameModeSuspend, @new.GameModeSuspend);

        // [S-3770] [S-3780] The formats and cadences every widget shares.
        void Value(string label, string before, string after)
        {
            if (before != after)
            {
                changes.Add(Strings.Format(locale, Str.Shell_Transfer_Change,
                    ("label", label), ("before", before), ("after", after)));
            }
        }

        Value(Strings.Get(locale, Str.LanguageRegion_Clock), old.Region.Clock.ToString(), @new.Region.Clock.ToString());
        Value(Strings.Get(locale, Str.Calendar_WeekStart_Label), old.Region.WeekStart.ToString(), @new.Region.WeekStart.ToString());
        Value(Strings.Get(locale, Str.Weather_UnitLabel), old.Region.Temperature.ToString(), @new.Region.Temperature.ToString());

        foreach (var row in Sync.UpdateCadence.Rows)
        {
            Value(row.Label.Text(locale),
                Sync.UpdateCadence.Every(locale, row, Sync.UpdateCadence.Amount(old.Refresh, row)),
                Sync.UpdateCadence.Every(locale, row, Sync.UpdateCadence.Amount(@new.Refresh, row)));
        }
    }

}
