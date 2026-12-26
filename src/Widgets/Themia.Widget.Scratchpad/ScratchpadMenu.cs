using System.Globalization;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Parts;
using Themia.Widget.Scratchpad;
using Themia.Sdk.Parts;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-1501] The scratchpad's options, all on its page ([S-3719]): Appearance ([S-3723]),
/// the drawing it shows ([S-24568]), the pen's colour and size, and apart from the pen whether its tools are shown. It has no settings page.
/// <para>
/// Clearing the drawing is <b>not</b> here. It lives on the pad itself, behind a confirmation,
/// because that is where the drawing is and because two ways to destroy the same thing is one too
/// many.
/// </para>
/// </summary>
internal static class ScratchpadMenu
{
    /// <summary>
    /// The inks the pen offers first: six that read on the pad in either theme ([S-1497]), the same
    /// as the tools'. Any other colour is one "Custom colour" away.
    /// </summary>
    private static ColorPreset[] PenColors() =>
        [.. InkPalette.Inks];

    private static DocumentWords Words() => new(
        ScratchpadStr.Scratchpad_Drawing.Text(),
        ScratchpadStr.Scratchpad_NoDrawings.Text(),
        ScratchpadStr.Scratchpad_Deleted.Text(),
        ScratchpadStr.Scratchpad_NoDrawings.Text(),
        ScratchpadStr.Scratchpad_Drawing.Text(),
        ScratchpadStr.Scratchpad_NewDrawing.Text(),
        ScratchpadStr.Scratchpad_Drawing.Text(),
        ScratchpadStr.Scratchpad_DeleteDrawing.Text(),
        ScratchpadStr.Scratchpad_DeleteQuestion.Text(),
        static name => ScratchpadStr.Scratchpad_DeleteBody.Format(("name", name)));

    /// <param name="pool">The drawings on this PC, or null where the host has none to offer.</param>
    public static void Lines(WidgetMenuLines menu, ScratchpadConfig config, INotes? pool)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);


        // [S-24568] Which drawing it shows, and the drawings themselves.
        menu.Lines.Add(DocumentMenuLines.Of(menu, Glyphs.Photo, Words(), pool, config.DrawingId, id => config.DrawingId = id));
        menu.Lines.Add(SettingsLine.Separator);

        // A pen always has a colour: no Default line.
        menu.Lines.Add(menu.Colour(ScratchpadStr.Scratchpad_PenColorLabel.Text(), config.EffectivePenColor, value => config.PenColor = value,
            PenColors(), defaultText: null));

        // The width is in pixels and stays in pixels however the widget is resized: a pen has a nib,
        // so a bigger pad shows more drawing rather than a fatter line.
        menu.Lines.Add(menu.Slider(ScratchpadModule.Glyph, ScratchpadStr.Scratchpad_PenSizeLabel.Text(),
            config.EffectivePenWidth, InkGeometry.ThinnestPen, InkGeometry.WidestPen, 1d, Pixels, value => config.PenWidth = value));

        // [S-19003] The pad's tools, apart from the pen: its part.
        PartLines.Add<ScratchpadPart, ScratchpadParts>(menu, config);
    }

    /// <summary>"3 px".</summary>
    internal static string Pixels(double width) => string.Create(CultureInfo.InvariantCulture, $"{width:0.#} px");
}
