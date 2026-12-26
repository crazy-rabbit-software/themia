namespace Themia.Sdk.Kit;

/// <summary>
/// [S-6745] The app's own chrome (the edit bar, the menus, the view bar, the notices, the pickers, the
/// layout editor's window, the card's own states) is drawn from the family's tokens like a widget;
/// what Windows or Karpo measure for a piece of chrome, and the family has no token for, is named here,
/// each with where it comes from. These are not a widget's: the source guard fails on a module or one
/// of the family's blocks that names them ([S-6747]). A spacing of the chrome's own is on the scale
/// (<see cref="FamilySpace"/>); only a measurement is a metric.
/// </summary>
public static class ShellMetrics
{
    /// <summary>Windows' overlay corner radius (<c>OverlayCornerRadius</c>): a flyout, a menu, a notice, a window's cards, the edit bar.</summary>
    public const double OverlayRadius = 8;

    /// <summary>The thin chevron Windows draws beside words in its menus and breadcrumbs (a row's ›, a trail's ›, a select's ⌄).</summary>
    public const double Chevron = 12;

    /// <summary>Windows Settings' 20 icon box: the icon grid's glyphs, the XL view bar's marks beside its 20 words.</summary>
    public const double IconBox = 20;

    /// <summary>[S-3715] A flyout's lift (elevation 32): a key light 8 DIPs down, blurred over 32; darker on the dark theme, where a lighter one would not show.</summary>
    public static class Shadow
    {
        public const float Elevation = 32;

        public const float OffsetY = 8;

        public const float Blur = 32;

        public const float OpacityLight = 0.18f;

        public const float OpacityDark = 0.42f;
    }

    /// <summary>[S-24261] The sign of a paused display: a line of body text in a pill a little taller than a control.</summary>
    public static class PauseSign
    {
        public const double Height = 36;

        public const double Radius = Height / 2;
    }

    /// <summary>
    /// [S-2320] The edit bar, Karpo's command bar (karpo-app, docs/widgets.md §575, §578, §608): one row 48
    /// tall (8, a 32 control, 8), 8 under the work area's top; an entry 12, its 16 icon, 8, its words, 12
    /// (40 with its icon alone), entries 4 apart; 8, the 20 hairline, 8; the selection's 256 room; a
    /// 16 gutter; the errors' 40 room; 4; Add; 8; Done (at least 80), 8 from the bar's end.
    /// </summary>
    public static class Bar
    {
        /// <summary>Around the row of controls, and between Add and Done.</summary>
        public const double Pad = 8;

        /// <summary>An entry's and a button's height.</summary>
        public const double Control = 32;

        public const double Height = Pad + Control + Pad;

        /// <summary>The bar's top under the work area's.</summary>
        public const double Top = 8;

        /// <summary>Between two entries, and between the errors' room and Add.</summary>
        public const double EntryGap = 4;

        /// <summary>Inside an entry: before its icon and after its words.</summary>
        public const double Lead = 12;

        public const double Icon = 16;

        /// <summary>Between an entry's icon and its words.</summary>
        public const double IconGap = 8;

        /// <summary>An entry with its icon alone (a narrow display; the errors' button).</summary>
        public const double IconOnly = Lead + Icon + Lead;

        /// <summary>[S-2323] The room either side of the divider's hairline.</summary>
        public const double DividerRoom = 8;

        /// <summary>The divider's hairline height.</summary>
        public const double Divider = 20;

        /// <summary>[S-2324] The selection's room, kept whether anything is selected or not.</summary>
        public const double Selection = 256;

        /// <summary>After the selection's room.</summary>
        public const double Gutter = 16;

        /// <summary>[S-2324] The least an entry's words are cut to before it shows its icon alone.</summary>
        public const double NameLeast = 40;

        /// <summary>Done's least width.</summary>
        public const double DoneLeast = 80;

        /// <summary>[S-2321] The open entry's accent pill at its foot.</summary>
        public const double PillWidth = 16;

        public const double PillHeight = 3;

        public const double PillRadius = PillHeight / 2;

        /// <summary>[S-13701] An entry's count badge (WinUI's InfoBadge): 16 tall, a pill, over its icon's top end corner.</summary>
        public const double Badge = 16;

        public const double BadgeRadius = Badge / 2;

        /// <summary>[S-13701] Inside the badge, either side of its number.</summary>
        public const double BadgePad = 4;

        /// <summary>[S-13701] How far the badge stands out past its icon's corner (inside the entry's 32: the icon stands 8 in).</summary>
        public const double BadgeOut = 6;
    }

    /// <summary>
    /// [S-2325] A page's flyout (Karpo's §575, §584): 580 wide (a 16 gutter either side of 548 of cards),
    /// 12 off the bar, its beak 8 tall and 16 across pointing at its entry, at most 70 % of the work
    /// area tall, 12 from the work area's sides where it is pushed in.
    /// </summary>
    public static class Flyout
    {
        public const double Width = 580;

        public const double Gutter = 16;

        public const double Cards = Width - (2 * Gutter);

        /// <summary>Off the bar: the beak's 8 and 4 of air before its tip.</summary>
        public const double Gap = 12;

        public const double BeakHeight = 8;

        public const double BeakWidth = 2 * BeakHeight;

        /// <summary>The most of the work area's height a flyout takes before it scrolls.</summary>
        public const double MostShare = 0.7;

        /// <summary>Kept from the work area's sides.</summary>
        public const double EdgeMargin = 12;
    }

    /// <summary>
    /// [S-11707] [S-13600] [S-13610] The add page (Karpo's §593, §578: <c>PanelMetrics.TileLeast</c>, <c>TileTwoLines</c>;
    /// its old side list's items, <c>NavItem</c>, <c>NavPitch</c>): as wide as the bar, flush under it at a flyout's gap,
    /// no beak; the rail 240 wide (the search box over its items, each 36 tall, 4 apart, the accent's 3 × 16 pill
    /// on the chosen one, its icon at 16, its name at 48, its count 12 from its end), 48 with icons alone; tiles of at
    /// least 200 filling the list's width, 4 apart, each 52 tall (its icon 12 in, its name and one caption line 12
    /// after it), 16 off the rail; a family's head 36 tall over its stack; beside the list the 360 preview pane, 16
    /// off it, its picture box 240 tall, 16 in.
    /// </summary>
    public static class AddPage
    {
        public const double TileLeast = 200;

        public const double TileGap = 4;

        /// <summary>A tile's height: two lines of words (Karpo's <c>TileTwoLines</c>).</summary>
        public const double Tile = 52;

        /// <summary>Inside a tile: before its icon, between the icon and the words, after the words.</summary>
        public const double TilePad = 12;

        /// <summary>[S-13600] The preview pane's width beside the tiles.</summary>
        public const double Preview = 360;

        /// <summary>[S-13600] Between the tiles and the preview pane.</summary>
        public const double PreviewGap = 16;

        /// <summary>[S-13600] Inside the preview pane, round its picture box and words; and round the picture inside its box.</summary>
        public const double PreviewPad = 16;

        /// <summary>[S-13600] The preview's picture box: as wide as the pane less its padding, this tall.</summary>
        public const double PreviewPicture = 240;

        /// <summary>[S-13602] The tile's glyph in the preview's picture box until its picture is drawn.</summary>
        public const double PreviewGlyph = 48;

        /// <summary>[S-13610] The rail's width: the search box's, and its items' (Karpo's side list, NavigationView's pane).</summary>
        public const double Rail = 240;

        /// <summary>[S-13616] The rail with its icons alone (NavigationView's compact pane).</summary>
        public const double RailCompact = 48;

        /// <summary>[S-13610] Between the rail and the tiles.</summary>
        public const double RailGap = 16;

        public const double SearchWidth = Rail;

        /// <summary>[S-13610] A rail item's height (Karpo's <c>NavItem</c>), and between two (its <c>NavPitch</c> less it).</summary>
        public const double RailItem = 36;

        public const double RailItemGap = 4;

        /// <summary>[S-13610] A rail item's icon's start, and its name's (Karpo's 16 and 48, a page row's).</summary>
        public const double RailIconAt = 16;

        public const double RailNameAt = 48;

        /// <summary>[S-13610] A rail item's count, this far from its end.</summary>
        public const double RailCountEnd = 12;

        /// <summary>[S-13610] The chosen item's pill (NavigationView's selection indicator): 3 × 16 at its start.</summary>
        public const double RailPillWidth = 3;

        public const double RailPillHeight = 16;

        /// <summary>[S-13610] The pill's ends are round: half its width.</summary>
        public const double RailPillRadius = RailPillWidth / 2;

        /// <summary>[S-13612] A family's head over its stack; its fill reaches this far out past the tiles' start.</summary>
        public const double FamilyHead = 36;

        public const double FamilyHeadInset = 8;

        /// <summary>[S-13612] How far a family's head stands above where a heading would: its words where a heading's stand.</summary>
        public const double FamilyHeadRise = (FamilyHead - FamilyType.BodyLine) / 2;
    }

    /// <summary>
    /// [S-14911] The widget gallery's window: four fifths of the work area each way (never under 1200 by 640 where the work
    /// area holds that: a 1280 by 720 display's well still holds eight tiles across), 24 from its sides and foot at the least, a flyout's gap under the bar; 16 inside it: the
    /// categories' rail 200 wide on the left (the add page's rail, its items 36 tall), the panel 280 wide on the right,
    /// and between them the title line (48) over the well the cards stand in, 8 inside it; a style's preview in the panel
    /// at most 132 × 96, 8 apart.
    /// </summary>
    public static class WidgetGallery
    {
        /// <summary>[S-14911] The window's share of the work area, each way.</summary>
        public const double Share = 0.8;

        /// <summary>[S-14911] The least the window is where the work area holds it.</summary>
        public const double MinWidth = 1200;

        public const double MinHeight = 640;

        /// <summary>[S-14911] Inside the window, and between its tabs' line and its well.</summary>
        public const double Pad = 16;

        /// <summary>[S-16401] [S-16559] The line of tabs, the hint and the search box over the well: a tab's own height.</summary>
        public const double Head = Page.Tabs;

        /// <summary>[S-16559] From the window's top to the tabs (owner, 2026-11-23: "a little less spacing on the top and bottom").</summary>
        public const double HeadInset = 8;

        /// <summary>[S-16559] From the tabs to the well.</summary>
        public const double HeadGap = 4;

        /// <summary>[S-16402] [S-16557] The search box at the tabs' line's end, always open; on a narrow window at most a quarter of its line.</summary>
        public const double Search = 280;

        /// <summary>[S-16566] The least the search box is narrowed to for the short hint beside the tabs.</summary>
        public const double SearchLeast = 200;

        /// <summary>[S-23470] [S-24040] A part of the head's switch of pictures, across; it is <see cref="Bar.Control"/> tall, rim included.</summary>
        public const double SwitchPart = 32;

        /// <summary>[S-23470] The small picture drawn on each part.</summary>
        public const double SwitchPictureWidth = 16;

        public const double SwitchPictureHeight = 12;

        /// <summary>[S-23470] The two lines of words of a picture: their share across, the second's shorter.</summary>
        public const double SwitchLineLong = 8, SwitchLineShort = 5;

        /// <summary>[S-24040] The icon of a desktop icon's picture beside its lines of words, and alone.</summary>
        public const double SwitchIcon = 8, SwitchIconAlone = 10;

        /// <summary>[S-16721] A widget's title over its card (Caption, one line) and the room under it, DIPs: the bento counts it in whole cells.</summary>
        public const double Title = 22;

        /// <summary>[S-16725] A section's heading in Quick settings (BodyStrong, one line) and the room under it, DIPs.</summary>
        public const double Heading = 28;

        /// <summary>[S-14911] Inside the well, from its edge to the cards' room.</summary>
        public const double WellPad = 8;

        /// <summary>[S-14913] The scroll bar's room at the well's end.</summary>
        public const double ScrollBar = 12;

        /// <summary>From the work area's sides and foot, at the least.</summary>
        public const double Margin = 24;
    }

    /// <summary>
    /// [S-2305] A page's sections, cards and rows (Karpo's PanelMetrics): a heading 24 after the previous
    /// group and 8 over its cards; cards 4 apart and radius 4, 16 under the last; a row 48 tall, 60 with a
    /// caption, its icon at 16, its name at 48, its control ending 16 from the card's edge.
    /// </summary>
    public static class Page
    {
        public const double SectionTop = 24;

        public const double HeadingGap = 8;

        public const double CardGap = 4;

        public const double Bottom = 16;

        public const double CardRadius = 4;

        public const double OneLine = 48;

        public const double TwoLines = 60;

        public const double IconAt = 16;

        /// <summary>
        /// [S-2377] A row's icon (its icon column's, a foot button's, a button beside a row's, an option's): its glyph 16 (Karpo's
        /// <c>PanelMetrics.Icon</c>) whatever size it was built at, in a slot as large that scales down what is larger and never
        /// cuts it.
        /// </summary>
        public const double IconGlyph = FamilyShape.Icon;

        public const double IconSlot = IconGlyph;

        public const double NameAt = 48;

        public const double EndInset = 16;

        /// <summary>[S-2349] [S-20120] One level: how much further in a child section stands than the row it belongs to (Karpo's <c>IndentStep</c>).</summary>
        public const double IndentStep = 28;

        /// <summary>[S-20120] How far in level <paramref name="level"/> stands: one step for each level, the same everywhere.</summary>
        public static double Indent(int level) => Math.Max(0, level) * IndentStep;

        /// <summary>[S-20120] Where the words of a row of <paramref name="level"/> start, and what such a row opens (<c>SettingsRows.Opened</c>).</summary>
        public static double WordsAt(int level) => NameAt + Indent(level);

        /// <summary>
        /// [S-20501] Inside a button that stands alone in an opened card, before and after its words (on a page it has none: its
        /// words start at the cards' edge).
        /// </summary>
        public const double FootPad = Label;

        /// <summary>[S-20501] Where that button starts, so that its words start where the names of its level's rows do.</summary>
        public static double FootAt(int level) => WordsAt(level) - FootPad;

        /// <summary>
        /// [S-20500] Where the middle of a slider's thumb stands at stop <paramref name="stop"/> of <paramref name="stops"/>: the thumb
        /// stays whole on the track, so the first stop is half a thumb in and the last half a thumb before its end.
        /// </summary>
        public static double StopAt(int stop, int stops, double track, double thumb)
            => (thumb / 2) + (stops > 1 ? Math.Clamp(stop, 0, stops - 1) * (track - thumb) / (stops - 1) : 0);

        /// <summary>[S-20500] A stop's tick over and under a slider's track, as tall as Windows' and as far from the thumb's middle.</summary>
        public const double Tick = 4;

        public const double TickFrom = 6;

        /// <summary>[S-20120] The room from there to where a card's controls end.</summary>
        public static double WordsRoom(int level) => Flyout.Cards - WordsAt(level) - EndInset;

        /// <summary>A control's height (a box, a button).</summary>
        public const double Control = 32;

        /// <summary>A number box's and a text box's width.</summary>
        public const double ControlWide = 240;

        /// <summary>[S-2302] A number box's − and + inside it: 28 squares, 2 from its end; the room its words leave them.</summary>

        /// <summary>[S-20122] A slider's track, the least and the most its words' (or its box's) column takes, 12 between them.</summary>
        public const double SlideTrack = 140;

        public const double SlideWords = 112;

        public const double SlideWordsMost = 160;

        /// <summary>[S-23312] The least a day's cell of the date picker is across; the seven share the room they have.</summary>
        public const double MomentDay = 32;

        /// <summary>[S-23312] A day's cell from top to bottom: beside a clock, and in a calendar alone.</summary>
        public const double MomentDayTall = 36;

        public const double MomentDayTallAlone = 40;

        /// <summary>[S-23310] The clock dial across: its natural, and the least it is drawn at.</summary>
        public const double MomentDial = 232;

        public const double MomentDialLeast = 200;

        /// <summary>[S-23310] The time over or beside the dial: its hour's and its minutes' tile, and AM and PM in a column after them.</summary>
        public const double MomentTile = 64;

        public const double MomentTileTall = 56;

        public const double MomentHalf = 48;

        /// <summary>[S-20127] A greyed row's swatch and picture at its end, dimmed with its words.</summary>
        public const double GreyedOpacity = 0.4;

        public const double Spin = 28;

        public const double SpinInset = 2;

        public const double SpinsRoom = (2 * Spin) + (4 * SpinInset);

        /// <summary>The room one button inside a box takes at its end (Browse, the day's and the time's selector).</summary>
        public const double SpinRoom = Spin + (2 * SpinInset);

        public const double ActionLeast = 120;

        public const double ActionMost = 240;

        /// <summary>[S-2307] A sub-page's back head.</summary>
        public const double BackHead = 32;

        /// <summary>[S-2340] The selection page's header card, its tile and the tile's glyph.</summary>
        public const double HeaderCard = 80;

        public const double HeaderTile = 48;

        public const double HeaderGlyph = 24;

        /// <summary>The words (On, Off) before a switch.</summary>
        public const double SwitchWords = 40;

        /// <summary>[S-2302] Windows' toggle switch: a 40 × 20 track with a 12 knob, centred in its height.</summary>
        public const double SwitchWidth = 40;

        public const double SwitchHeight = 20;

        public const double Knob = 12;

        public const double KnobInset = (SwitchHeight - Knob) / 2;

        /// <summary>[S-2305] How far a row is lit when a deep link lands on it.</summary>
        public const int LitMs = 1500;

        /// <summary>
        /// [S-2317] Words to their control (Karpo's <c>PanelMetrics.Label</c>, WinUI's 12 between a control and its
        /// label): a value said before its chevron's room or its button, a button's words in from its sides.
        /// </summary>
        public const double Label = 12;

        /// <summary>[S-2317] Every chevron's middle this far in from its control's end (Karpo's <c>ChevronIn</c>, §548).</summary>
        public const double ChevronIn = 20;

        /// <summary>[S-2317] The room an expander's, a picker's or a link's chevron takes at a card's end: a 32 button, 4 in (Karpo's <c>ChevronRoom</c>).</summary>
        public const double ChevronRoom = 4 + Control;

        /// <summary>[S-2317] A chevron's end this far in from its control's end: its middle 20 in, half of its 12 after it.</summary>
        public const double ChevronOff = ChevronIn - (Chevron / 2);

        /// <summary>[S-2318] A row's button and a value's reset at most this wide, the value column's (Karpo's <c>ActionWide</c>: 120..240).</summary>
        public const double ButtonMost = ControlWide;

        /// <summary>[S-2318] Between two buttons that only act standing side by side (Karpo's §578 foot buttons, 8 apart) and under the card before them.</summary>
        public const double FootGap = 8;

        /// <summary>[S-2345] A tab strip (Karpo's §592, WinUI's SelectorBar): a control's 32 and its pill's room, 8 under the card before it and over the chosen tab's cards.</summary>
        public const double Tabs = Control + 8;

        public const double TabsGap = 8;

        /// <summary>[S-2345] Inside a tab, before and after its words; tabs 4 apart.</summary>
        public const double TabPad = 12;

        public const double TabGap = 4;

        /// <summary>
        /// [S-2380] The Layout tab's pictures: fixed cells two across the card they open in ([S-24106]), 8 from its edges and apart both ways, a DIP narrower than their half so that no display scale rounds them over the edge; in each, 12 in, the
        /// look's picture in a box 132 tall (the card scaled down as one to fit it, never up) and its name's line 8 under it.
        /// </summary>
        public const int StyleColumns = 2;

        public const double StyleGap = 8;

        public const double StyleCell = ((Flyout.Cards - (2 * FamilyShape.Hairline) - ((StyleColumns + 1) * StyleGap)) / StyleColumns) - FamilyShape.Hairline;

        public const double StylePad = 12;

        public const double StylePicture = 132;

        public const double StyleName = 20;

        public const double StyleCellHeight = StylePad + StylePicture + StyleGap + StyleName + StylePad;

        /// <summary>
        /// [S-24352] The Appearance's styles: tiles four across the page, <see cref="StyleGap"/> apart, each a picture 64 tall over its
        /// name's 28; the picture split along a line that leans <see cref="TileLean"/> degrees through its middle, light before it and dark after.
        /// </summary>
        public const int TileColumns = 4;

        public const double TilePicture = 64;

        public const double TileName = 28;

        public const double TileLean = 16;

        /// <summary>A card in the picture is drawn at this share of its size, its corners with it.</summary>
        public const double TileScale = 0.5;

        /// <summary>[S-24352] The card pictured in a tile: how far it stands in, its words' size, its graph's height and bars.</summary>
        public const double TileCardIn = 8;

        public const double TileWords = 8;

        public const double TileGraph = 24;

        /// <summary>[S-24351] An accent's dot at its row's end, the ring round the one that holds and the room it stands in; a corner's button.</summary>
        public const double Dot = 24;

        public const double DotRing = 32;

        public const double DotRound = Dot / 2;

        public const double DotRingRound = DotRing / 2;

        public const double DotRingInset = (DotRing - Dot) / 2;

        public const double CornerWide = 44;

        public const double CornerPicture = 18;

        /// <summary>[S-24351] The least the words after a slider's track take, so that the tracks of rows under each other nearly line up.</summary>
        public const double SlideEnd = 40;

        /// <summary>[S-24360] The preview's outline round what a setting changes, how far off it stands and its label's room before and after its words.</summary>
        public const double Outline = 2;

        public const double OutlineOff = 3;

        public const double OutlinePad = 6;

        /// <summary>[S-24361] Texts and small marks this near each other are one part (a month's days), other parts <see cref="OutlinePad"/>.</summary>
        public const double OutlineReach = 24;

        /// <summary>[S-2380] The held look's rim, the accent's, as a focused control's ring is thick.</summary>
        public const double StyleRim = 2;

        /// <summary>
        /// [S-2317] A thing put in order's handle at its row's start (Karpo's §551 <c>Handle</c>): 16 wide.
        /// [S-20641] At the card's edge, before the icon: its thing's icon and name stand where
        /// every row's do, so what the thing opens starts at its name as everywhere.
        /// </summary>
        public const double Handle = 16;

        public const double HandleIn = 0;
    }

    /// <summary>
    /// [S-2308] An inline picker inside its card (Karpo's PickerMetrics, §670): 12 in, radio rows 36 tall
    /// (more than six in up to three columns, each at least 180), 36 swatches 4 apart, a lookup's
    /// eight results, the custom colour's 96 spectrum.
    /// </summary>
    public static class Inline
    {
        public const double Pad = 12;

        public const double Option = 36;

        public const double OptionLeast = 180;

        public const int Columns = 3;

        public const int InColumn = 6;

        public const int Found = 8;

        public const double Swatch = 36;

        public const double SwatchGap = 4;

        /// <summary>A swatch's corners, and the accent ring round the one that holds (its width, its gap) and its corners.</summary>
        public const double SwatchRadius = 2;

        public const double Ring = 2;

        public const double RingRadius = SwatchRadius + Ring;

        public const double Spectrum = 96;
    }

    /// <summary>
    /// [S-911] The view bar's three sizes (M, L, XL): a chip at least this tall, and this square when it
    /// shows the mark alone. Its words are the family's Caption, Body and Title (regular), its marks the
    /// family's 16 icon (the 20 icon box at XL), its paddings on the scale.
    /// </summary>
    public static class ViewBar
    {
        public const double SquareM = 28;

        public const double SquareL = 32;

        public const double SquareXl = 40;

        /// <summary>A view's name is cut past this.</summary>
        public const double NameMaxWidth = 220;

        /// <summary>[S-13401] The dots style's dot at M, L and XL; the shown view's pill is <see cref="DotPill"/> dots long.</summary>
        public const double DotM = 6;

        public const double DotL = 8;

        public const double DotXl = 10;

        public const double DotPill = 3;
    }

    /// <summary>[S-881] A notice: Windows' toast width; an action under the detail at least this wide.</summary>
    public static class Notice
    {
        public const double Width = 364;

        public const double ActionMinWidth = 96;
    }

    /// <summary>[S-891] The error details' flyout: 320 wide, scrolling past 240.</summary>
    public static class Details
    {
        public const double Width = 320;

        public const double MaxHeight = 240;
    }

    /// <summary>
    /// The app-layout editor, Themia's one window, as Windows' settings pages: a 48 title bar, a page at
    /// most 1000 wide inset 36. Its rows are the settings pages' own (<see cref="Page"/>, [S-20485]).
    /// </summary>
    public static class Window
    {
        public const double TitleBar = 48;

        public const double PageMaxWidth = 1000;

        public const double PageInset = 36;
    }

    /// <summary>
    /// The layout editor's window as it opens (the picture and the chosen pane's rows in sight) and its picture of the
    /// panes: at most 280 tall, an 8 divider between two panes (its grab area, with a 10 grip glyph), the ring round the
    /// chosen pane, a pane's glyph where what it opens has no icon.
    /// </summary>
    public static class LayoutEditor
    {
        public const double WindowWidth = 1000;

        public const double WindowHeight = 900;

        public const double MaxCanvasHeight = 280;

        public const double Divider = 8;

        public const double Grip = 10;

        public const double ChosenRing = 2;

        public const double PaneGlyph = 24;
    }

    /// <summary>
    /// [S-903] The icon grid: 32 cells, the glyph in Settings' 20 icon box; [S-6440] the font list 360 tall;
    /// [S-2221] the widget picker's rows (Karpo's 32, a heading or an entry) and its search results (48:
    /// a name over where it lives), its own and not a widget's rows.
    /// </summary>
    public static class Picker
    {
        public const double Row = 32;

        public const double Result = 48;

        /// <summary>[S-13605] An icon's square in the icon picker (Karpo's §249, §682: 40 DIP, its glyph 20).</summary>
        public const double Cell = 40;

        public const double Glyph = IconBox;

        /// <summary>[S-13605] The icon picker's one height under its search (Karpo's <c>PickerHeightDip</c>, <c>MostTall</c>): it scrolls inside.</summary>
        public const double IconsTall = 400;

        public const double FontListHeight = 360;
    }
}

/// <summary>
/// [S-6746] The chrome's colours by what they mean: the theme brushes a flyout, the bar, the card itself,
/// a drawn switch and the accent's pressed states are painted with, which no widget may use (a widget's
/// colours are <see cref="ColourRole"/>s). The guard fails on a module or a block that names one ([S-6747]).
/// </summary>
public enum ShellRole
{
    /// <summary>A flyout's solid sheet (the menus, the pages).</summary>
    Flyout,

    /// <summary>A flyout's and a notice's stroke.</summary>
    FlyoutStroke,

    /// <summary>The acrylic of the edit bar and the chrome that shares its frame.</summary>
    Acrylic,

    /// <summary>An opaque sheet a step over the base: a notice, a colour swatch with no colour.</summary>
    Raised,

    /// <summary>A window's page layer (the layout editor's assigned pane).</summary>
    Layer,

    /// <summary>The card's opaque base, under its fill (the card, its markers, the view bar's fill).</summary>
    CardBase,

    /// <summary>The card's translucent fill.</summary>
    CardFill,

    /// <summary>The card's stroke (the card, the view bar, the layout editor's panes).</summary>
    CardStroke,

    /// <summary>Accent words and glyphs on the chrome (the shown view, a picked font, a command of the accent).</summary>
    AccentText,

    /// <summary>The accent pointed at and pressed (a lit toggle), and greyed (a switch that is on but disabled).</summary>
    AccentHover,

    AccentPressed,

    AccentDisabled,

    /// <summary>Words and glyphs on a disabled accent.</summary>
    TextOnAccentDisabled,

    /// <summary>A standard control pointed at (the view bar's raised chip).</summary>
    ControlHover,

    /// <summary>A control's stroke pointed at (a swatch).</summary>
    ControlStrokeHover,

    /// <summary>A drawn switch that is off: its track, and greyed with its rim (its rim is <see cref="ColourRole.ControlStrongStroke"/>).</summary>
    SwitchTrack,

    SwitchTrackDisabled,

    SwitchRimDisabled,

    /// <summary>A strong fill (the card's resize marks).</summary>
    StrongFill,

    /// <summary>[S-2308] An opened inline picker's ground inside its card: Windows' secondary card fill.</summary>
    CardSecondary,
}

/// <summary>[S-6746] The theme resource each shell role is drawn with: the one table.</summary>
public static class ShellRoles
{
    private static readonly Dictionary<ShellRole, string> Keys = new()
    {
        [ShellRole.Flyout] = "SolidBackgroundFillColorQuarternaryBrush",
        [ShellRole.FlyoutStroke] = "SurfaceStrokeColorFlyoutBrush",
        [ShellRole.Acrylic] = "AcrylicBackgroundFillColorDefaultBrush",
        [ShellRole.Raised] = "SolidBackgroundFillColorTertiaryBrush",
        [ShellRole.Layer] = "LayerFillColorDefaultBrush",
        [ShellRole.CardBase] = ColourRoles.CardBase,
        [ShellRole.CardFill] = ColourRoles.CardFill,
        [ShellRole.CardStroke] = "CardStrokeColorDefaultBrush",
        [ShellRole.AccentText] = "AccentTextFillColorPrimaryBrush",
        [ShellRole.AccentHover] = "AccentFillColorSecondaryBrush",
        [ShellRole.AccentPressed] = "AccentFillColorTertiaryBrush",
        [ShellRole.AccentDisabled] = "AccentFillColorDisabledBrush",
        [ShellRole.TextOnAccentDisabled] = "TextOnAccentFillColorDisabledBrush",
        [ShellRole.ControlHover] = "ControlFillColorSecondaryBrush",
        [ShellRole.ControlStrokeHover] = "ControlStrokeColorSecondaryBrush",
        [ShellRole.SwitchTrack] = "ControlAltFillColorSecondaryBrush",
        [ShellRole.SwitchTrackDisabled] = "ControlAltFillColorDisabledBrush",
        [ShellRole.SwitchRimDisabled] = "ControlStrongStrokeColorDisabledBrush",
        [ShellRole.StrongFill] = "ControlStrongFillColorDefaultBrush",
        [ShellRole.CardSecondary] = "CardBackgroundFillColorSecondaryBrush",
    };

    /// <summary>The resource key of <paramref name="role"/> (a <c>…Brush</c> name).</summary>
    public static string Key(ShellRole role) => Keys.TryGetValue(role, out var key)
        ? key
        : throw new ArgumentOutOfRangeException(nameof(role), role, "not a shell role");

    /// <summary>Every shell role, in declaration order.</summary>
    public static IReadOnlyList<ShellRole> All { get; } = Enum.GetValues<ShellRole>();
}
