# Widget design rules (the owner's, verbatim)

The one checklist every widget is judged against. Each rule is the owner's own words with its date. Nothing here
is a helper's reading of them, and **no exemption exists unless the owner granted it in words** (quote it under the
rule). A check script, a SPEC entry or a render option that allows less than a rule here is wrong, not the rule.

The widget audit (kept outside this repository) renders every kind in every state at many sizes, runs the
machine checks, then has independent reviewers judge every kind against **every** rule below and records a
pass/fail per kind × rule. A widget change is done only when that audit passes.

## Layout

- **WR-1 No space at the top.** 2026-11-19: "no this is fine if it happens, but there should not be a space at the
  top"; "the drive widget still has a fucking space at the top, maybe also at the bottom. make sure that this does
  not happen anywhere."
- **WR-2 Items touch: no spacing between them.** 2026-11-19: "in terms of design i want the widgets all to have the
  same design philosopy, the items have no spacing between them and they try to take up the whole space from top to
  bottom and left to right."
- **WR-3 Items reach from edge to edge.** Same quote as WR-2, and 2026-11-19: "and the items dont reach from edge to
  edge. how did you miss that? you might have missed this for others too." An item's box (its row band, cell, hover
  area) runs from the card's left edge to its right edge, the first from the card's top; the inset is padding inside
  the item, never a margin round the items.
- **WR-4 Items keep their fixed size; the last one is cut.** 2026-11-20: "the widget items should actually have a fixed
  size. then when you change the height of a widget the items should not grow or shrink to fit all the way from the top
  to the bottom, they should just keep their size and the last item will be cutoff to some extent then." A repeated item
  never grows or shrinks with its card: the items stand from the content's top (WR-1), touching (WR-2), and the last one
  the card reaches is cut by its foot (or, for items side by side, its right edge).
  Replaced 2026-11-20, the earlier WR-4 "Items stretch to fill", 2026-11-19: "the weather forecast widget and others too
  the items still dont reach to the top and bottom. they still have a little / small gap. they should stretch if they
  dont reach all the way."
- **WR-5 Empty room only at the foot.** 2026-11-19, of a list with fewer items than its stated rows: "no this is fine if
  it happens, but there should not be a space at the top". Never a space above the first item or between items. Under
  the last item: a list with more items than its card holds has its last item cut by the card's foot (WR-4, 2026-11-20:
  "the last item will be cutoff to some extent then"); one with fewer items than room leaves the room under its last
  item empty.
  Replaced 2026-11-20, the earlier WR-5's "never a part row or leftover room under the last item: the items stretch to
  fill the card to its foot", from 2026-11-20: "now the weather forecast widget always has one block space at the
  bottom. this should obviously not be"; "same for the task widget, there is also a one block space at the bottom now.
  why is that?"; "right now all of the widgets have a space on the bottom, this means their size steps are not in sync
  with the item heights. fix this if you are not already fixing it."; "the calendar does not always stretch the contents
  to the top and bottom although it would be easily possible."
- **WR-6 Items have one fixed size; widgets step by one cell.** 2026-11-20: "the widget items should actually have a
  fixed size. then when you change the height of a widget the items should not grow or shrink to fit all the way from
  the top to the bottom, they should just keep their size and the last item will be cutoff to some extent then." And, of
  the widget's size, 2026-11-20: "the widgets should not have the size increments anymore but should be incrementable in
  steps of one." Every repeated item has one size, its optimal: its natural length in whole desktop grid cells along the
  axis it repeats; it is that size at every size of its card; all items of a widget are the same size. A widget resizes
  by one grid cell on each axis, whatever its items.
  Replaced 2026-11-20, the WR-6 "Items have an optimal size and stretch a little", 2026-11-20: "actually, the multiple
  of its children size should be relaxed, also that the size of the items can only be a defined block size, in general
  they should try to have a fixed block size but dont have to. for you to understand why i am changing this back again,
  if the widgets only have steps in increments of four or six for example, you cannot properly align them. lets not
  limit the user in the alignment. the items should have an optimal size and then they may stretch a little to fill up
  the remaining space. the widgets should not have the size increments anymore but should be incrementable in steps of
  one. does this make sense?"
  Replaced 2026-11-20, the earlier WR-6 "Items are whole grid cells", 2026-11-19: "items inside widgets should be
  designed in a way that they match the size of the grid on the desktop, for example they should be designed so that
  they are 3 blocks high or wide, that means that a widget that is 10 blocks hight should not show 4 items because then
  the items would have an uneven size which i dont want. do this for all the widgets."
- **WR-7 A reading and its caption stay together and scale up.** 2026-11-19, answers: Readouts "All together,
  scaled"; "Keep them together". The reading, its caption and its controls are one block that grows to fill.
- **WR-8 Clock without top and bottom space.** 2026-11-19: "the clock widget has too big of a space at the top and
  bottom."
- **WR-9 Calendar cells and numbers fill the card.** 2026-11-19: "the calendar does not follow this design philosophy
  for example. fix that"; answer "Bigger numbers too"; "the calendar does not match the fucking design rules i told
  you." 2026-11-20: "the calendar shows the individual events too early, the items should stay small for a little
  longer." A day cell keeps its small marks until it clearly holds a readable chip line. The month is a grid of the
  card, not a list: its day cells share the card (WR-4 and WR-6 are about a widget's repeated list items).
  2026-12-26, of the month's designs drawn (calm numbers; a wall calendar): "A and B should be both implemented as two
  different layouts."

- **WR-14 A face that scales scales down too.** 2026-11-19: "you should be able to make the clock even smaller than it
  is right now. for the widgets that can scale there should basically be no lower limit except for one that makes
  sense so you can still see the widget." A face that scales as one (a clock, a date, a reading) is sized down to where
  its smallest text is still read (9 DIP; a glyph 12) and never under the grid's least widget (32 DIP); rows and list
  items keep their one fixed size (WR-6; a list's least is one item).
- **WR-15 A running reading never moves.** 2026-11-20: "the clock right now changes its layout depending on the time
  that it shows because not all of the chars have the same width." (SPEC [S-14319]; the gap check judges a held reading
  by its template, `holds`.)

- **WR-17** *(Retired 2026-12-23 by WR-156; the code follows it until every widget resizes freely.)* **A widget grows only as far as its content uses the room.** 2026-11-23: "the now playing widget right now can be
  resized in the height as well for example, generally speaking this is good but the height resize should be limited to not
  exceed where the spacings at the bottom or top are not the same as they are in the other widgets too. to some extent limit
  the aspect ratio that the widget can have. do this for all widgets." A face that scales as one is never made taller than
  where it stands the inset from the card's top and foot at its width; an axis whose content is of a fixed extent (one item,
  a row of controls) stops at that extent; lists, graphs, pictures, grids and editors keep growing (SPEC [S-17100]..[S-17102]).

- **WR-18 A widget's layout does not change with its size.** 2026-12-08: "generally speaking a widget should not change
  its layout with its size." A widget shows the same parts in the same arrangement at every size of its range: no face
  that is a row in a small box and a readout over a graph in a larger one, no part that appears, goes or moves to another
  place when the card is resized. What may follow the size is what WR-4, WR-6 and WR-17 already say: how many items show,
  a plot's length, a face that scales as one.
- **WR-19 Widgets of one base have one size.** 2026-12-08, of the gallery's tabs: "a lot of the widgets that have the same
  underlying kind have a different size in the preview you just gave me, this should not be." Widgets built on the same
  base design stand at the same size wherever they are shown side by side (the gallery, a ready-made group): one width
  and one item height for every single item, one width and one row height for every list of a density.
- **WR-20 Nothing is drawn over text.** 2026-12-08: "calendar dots intersect the text, this should not be". A mark (an
  event dot, a badge, a bar) has its own room; it never touches or covers a number or a word.
- **WR-21 An item's value stands at one place; its unit elsewhere.** 2026-12-08: "the base of the disk widget should try to
  display the value of the metric on the same position all the time so that they nicely right align. for this you have to
  move the unit to somewhere else." The number at an item's end is right-aligned at the same place in every item, whatever
  its unit; a unit never stands after the number where it would push it.
  **Changed 2026-12-09:** "the unit should be shown in the same font size as the value itself"; "when no bar is shown it
  should just align to the right" and, with a bar, "this text should be centered above the progress bar". The value and
  its unit are one line; the value block ends at one place in every item (its right edge), the line right-aligned there
  without a bar and centred over the bar with one.
- **WR-22 Base designs, and how each widget fills one.** 2026-12-08: "in general i would like the clear distinction
  between base designs and when they get filled. we generally speaking mostly work in the base designs only and then just
  say how they get filled for the different widgets. so as a general rule i want you to try to extract the desingns of all
  the widgets out so that those are base designs that we can just easily implement for different widgets. you only have to
  do this for widgets that it makes sense on." A widget's look is a base design's; the widget says only what fills it (its
  data, its words, its glyph). A look is changed in the base, never in one widget. A widget that fits no base keeps its
  own design ("only ... for widgets that it makes sense on"). Not a deadline: "if this is too early we can also come back
  later to this if it makes more sense then."
- **WR-23 Two readings of one thing: one combined widget, and each alone.** 2026-12-08, of the item and the item with its
  graph: "i like how base 1 looks, i like how base 2 looks, but for both the up and download should be combined like the
  read and write of the disk is, not that there are two header lines for them. there should be separate widgets as well
  for upload, download, read and write, and the combined ones that are read/write and up/download." The combined widget
  is one item (one name, both rates in its detail line, one value); upload, download, read and write are each a widget of
  one item too.
- **WR-24 A graphed item's graph has types.** 2026-12-08: "there should also be different graph types for the graph
  versions of the base widget. like bar graph, candlestick, filled area and the line one. (others as well if they make
  sense)". The graph behind or under an item is drawn as the filled area, the line, bars or candles, the user's choice;
  the item itself is the same in each.
- **WR-25 What a base is.** 2026-12-09, on the review of the six base sheets: "we need to bring some order into this.
  first propose what you think a base even is. a base for me should be just the basic layout of an individual item designed
  in a way that individual components can be used or left out but that it still looks very similar. a base then gets used
  by differnt widgets, a widget is always scoped to display something like the cpu usage, memory usage, weather forecast
  etc." A base is one item's layout, its parts each used or left out; a widget is one thing shown in a base.
- **WR-26 A list is its base several times; a list and the gallery are no bases.** 2026-12-09: "the list version of a
  base is mostly just multiple of the individual bases together, except for maybe a special case like a table view."; of
  the device list sheet: "okey so device list is a base too, this should not be the case actually. we start with the most
  basic bases like the individual device, and then a device list is just that but with multiple devices, so it should not
  appear as own base here."; "gallery is not a base."
- **WR-27 The bases are code of their own; the widgets use it.** 2026-12-09: "now i want to go ahead and just work on the
  bases. the bases should also be completely extracted from the widgets code, the widgets than use the bases code. if we
  change something in the layout it should then automatically change for all the widgets because they use the base."
- **WR-28 The gauge is a base of its own; bar, bars, ring, signal and the phase month go.** 2026-12-09, of the item with
  its graph: "base 2 i like, but gauge style should be its own base, disk bars and memoery bars should not be a thing
  either. additionally drive ring should be removed, ping signal as well, moon phase month should be removed, the gauge
  look should be improved on though."
- **WR-29 A grid's cell is a design of its own.** 2026-12-09, of the list rows: "base 3 i like except for the grid types,
  the grid types should be designed not just rows inside an item, but actual fluent design. maybe icon on the topleft,
  etc... also so that it can be reused everywhere".
- **WR-30 A look is a base or it goes; no shared view that is no base.** 2026-12-09, told that the gauge, bar, bars,
  signal and ring "live inside the shared meter view, not as a base": "no, either they are their own base or they get
  removed. also the metric view should be removed as it does not fit into our concept. (the features of it should be moved
  into the individual widgets)".
- **WR-31 The item bases: the row item, a thinner one, and a column item.** 2026-12-09: "also as an item base add column
  item which is aranged in column form. also add a thinner version of the "row item/normal item"".
- **WR-32 The thin row item is one line.** 2026-12-09, shown the thin row as the 40-tall row of two lines: "the thin row
  should not show the text in two rows."
- **WR-33 The gauge carries its name, and the arc goes over it.** 2026-12-09, shown four gauge designs: "for gauge i like
  name under arc, but the arc should actually go over the name as well if the space allows it."
- **WR-34 The tile is the compact one.** 2026-12-09, shown four tile designs (A 160 x 120, B value forward, C compact
  110 x 100, D wide strip): "for the tiles i like how variant C looks".
- **WR-35 The column item is to be reworked; a narrow column too.** 2026-12-09, shown the column item (140 x 170, the
  parts stacked and centred): "the column items look very bad. they need to be overworked extremely. there should also be
  a narrow column design as well."
- **WR-36 The gauge is the 240 degree arc, its text centred, one line under the value, segments optional.** 2026-12-09,
  shown the half arc over value and name beside a 240 degree arc wrapping round them: "i like the 240 deg one. the text
  should be more centered though. now the arcs should also have the option to have segments, those segments should for
  example show the air quality segments, they are optional though and can also be colored. there should not be a second
  text line like the air quality uses for the "Fair" word".
- **WR-37 A gauge has a critical section, and takes the colour of the segment its value is in.** 2026-12-09: "or for cpu
  you should have a critical section like the last 5% or so. same for other metrics. the color of the gauge should then
  change to show the color of the segment the value is currently in."
- **WR-38 A column item is a column, not a tile.** 2026-12-09, shown four column designs (140 wide, 130 to 180 tall)
  and three narrow ones (70 to 90 wide): "none of these. the column items are more like tiles, they almost have an aspect
  ratio of 1 to 1. this should obviously not be. you can also rotate text if needed. redesign".
- **WR-39 A usage gauge's sections: caution from 70 %, critical from 90 %.** 2026-12-09, asked where the critical section
  should start, 95 % with no caution section or the rule the row item's bar already follows (caution 70 to 90 %, critical
  90 to 100 %): "Keep 70 / 90".
- **WR-40 No column item, narrow or normal.** 2026-12-09, shown the column item and the narrow column as tall columns
  (80 x 240 and 40 x 240, their texts turned): "remove the column design as they dont look good. both narrow and normal".
  This takes back the column item of WR-31 and the narrow column of WR-35.
- **WR-41 A list's reason stands inside its first item.** 2026-12-10, shown a list with nothing to show (Bluetooth off,
  mail empty) whose reason stood inside the one item at the least size and as a row of its own over the "--" items at
  larger ones, and asked where it should stand, inside the first item at every size or as a row of its own with a least of
  two rows: "Inside first item".
- **WR-42 The thin row item has no progress bar.** 2026-12-10: "the narrow base item should not have the progress bar."
- **WR-43 A gauge always shows its segments, each part of the value in its own segment's colour.** 2026-12-10: "the gauge
  should always show the segments, when the value is over the segment value as well." And: "the gauge should only show
  inside of the segment with the given color, not all of the segements in the max segment color." This changes WR-37's
  "the color of the gauge should then change to show the color of the segment the value is currently in": the value's arc
  is no longer one colour.
- **WR-44 An error or a widget not set up shows no items: its own base design.** 2026-12-10, shown lists whose first "--"
  item carried the reason and its button (WR-41) in every state, errors and the missing account included: "when there is
  an error or the widget is not properly setup it should not show the individual items anymore. there it should show a
  separate base design of the error message or of the setup prompt." For an error and for a widget not set up this takes
  back WR-41's first item and WR-10's kept face.
- **WR-45 The thin row's button has its own size.** 2026-12-10, shown a thin row (30 tall) whose button filled its height:
  "in the thin row the button should have a different size."
- **WR-46 A list with nothing to show shows that base design too.** 2026-12-10, asked what a list that works but has
  nothing to show does (empty inbox, Bluetooth turned off, still loading) now that an error and a widget not set up have
  their own base design (WR-44): "New base design too" (the choice read: empty, turned off and loading also drop the
  "--" items and show the same message design as an error, without the warning look). This takes back WR-41.
- **WR-47 Every widget switches to that base design.** 2026-12-10, asked which widgets switch to it on an error or when
  not set up: "Every widget" (the choice read: lists, single items, gauges, graphs and calendars all show the error or
  setup design in place of their face).
- **WR-48 A reading without data keeps its face.** 2026-12-10, asked what a gauge, graph or single item without data
  shows under WR-44 (no GPU in this PC, a sensor that gives nothing, ping without an answer): "Keep face with "--""
  (the choice read: the 19 Nov words stay; only real errors and missing setup switch to the new base design).
- **WR-49 The forecast's Row list stays.** 2026-12-10, asked whether the weather forecast's Row list style (each day a
  column: day, icon, high, upright bar, low) goes with the column item (WR-40): "Keep it".
- **WR-50 A drive without usage has no bar.** 2026-12-10, asked whether a network drive that is not connected keeps its
  empty bar now that the bar is a short one at the item's end (2026-11-23 he had said: "the network drives should show
  the progress bar even if they are not connected. otherwise they have empty looking space."): "No bar".
- **WR-51 A tile's value has one size per kind.** 2026-12-10, asked what a tile does with a value too wide for it
  ("3.4 MB/s"), shown that one tile drew its value smaller than its neighbours: "One size per kind" (the choice read:
  each kind's tiles use one fixed value size that fits its widest possible value; never changes while running, all tiles
  of a grid equal).
- **WR-52 The message is stacked and centred.** 2026-12-10, shown the error / setup / empty base (WR-44) as real renders
  in three variants (a row at the card's top, that row centred, stacked and centred): "V3 Stacked centred" (the choice
  read: icon over sentence over button, centred; the classic empty-state look on big cards, but it switches to the row
  form whenever the card is under about 100 tall).
- **WR-53 A single item, gauge or graph that is loading or offline keeps its face.** 2026-12-10, asked what one shows
  while it is only loading or offline, no error yet (lists switch to the message for these): "Keep face with "--""
  (the choice read: only a real error or missing setup swaps it for the message).
- **WR-54 Old data stays on show, with a little warning icon.** 2026-12-10, asked whether a list that cannot load for
  lack of network takes the error look or the quiet look: "actually if it is just a stale cache lets say, i want the
  widget to show normally and just somewhere in the corner show that the network is unavailable or similar. i dont want
  every widget to change if the network goes offline for example. they should as good as possible keep their old state
  and keep showing it with a little warning icon somewhere. makes sense?"
- **WR-55 The value block and its bar are wider; a long value grows to the left, the bar stays.** 2026-12-10, shown a
  tile whose price was cut ("418.62...") and the row items with their square bar (36 wide) under the value: "could we
  increase the width of the text area and the progress bar? (for all widgets in that matter) and additionally allow the
  value to grow to the left side as well. it should not move the progress bar though." Asked which part he meant:
  "Row item's value block". This changes his 2026-12-09 square bar ("the progress bar should basically have the width
  of the height, therfore square"). Same day, on the thin row's button in three sizes (WR-45): "B: 22 tall".
  Shown the block 36 (as it was), 48, 60 and 72 wide as renders: "B: 60 wide". Asked where a value narrower than its
  bar stands: "Right edge" (the choice read: the value ends at the item's right edge like values without a bar, so all
  values in a view line up; it grows to the left). This changes his 2026-12-09 "this text should be centered above the
  progress bar".
- **WR-56 The stock tile shows its price without the currency.** 2026-12-10, shown the stock tile cutting its price
  ("418.62...") under WR-51: "Price without currency" (the choice read: the tile shows "418.62"; row and thin row
  keep "418.62 USD"; currency in the tooltip). *(Replaced 2026-12-25, of the title bar: "the stock precentage gain should be on the left and all the
  way on the right should be the value with the currency shown as well. (i should be able to choose the display currency as well, it should just do
  a simple remapping of the current value, no historical remapping needed.)" Meaning: the change after the name, the price with its currency at the right
  end, the last to go; a stock has a Currency setting, which converts what is shown at today's rate.)*
- **WR-57 Top processes takes the standard looks and styles.** 2026-12-11, of the installed build: "the top processes
  dont have our standardized looks yet. they just have a density selector which does not do anything. they should also
  have the different styles as well. possibly not even a density selector".
- **WR-58 An old single-reading widget that has a replacement goes.** 2026-12-11: "cpu load, memory in use, these
  "old" widgets are not needed anymore as they dont match the design properly anymore", "remove them. tell me which
  ones you removed". Asked which of the 87 single-reading widgets: "only remove the ones that have a replacement
  implemented already". Asked what happens to one a desktop still holds: "Drop them" (the choice read: every removed
  widget disappears from the desktop and leaves a hole where it stood).
- **WR-59 The stopwatch and the widgets of its category are reworked on the base philosophy.** 2026-12-11: "a widget
  like the stopwatch one is not implemented in the same style as the other widgets. it just does not fit into it. you
  should improve its design and keep our base philosophy in mind. also the other widgets in the same category, like
  the timer one should get the same rework. decide yourself which ones need the rework as well."
- **WR-60 A tile can change its size; its setting is named as everywhere else.** 2026-12-11: "additionally the base
  tile should be able to change its size. for example the weather summary is now not able to change its size, this
  should not be. you can choose yourself, either you implement that the tile can have different sizes or you implement
  a new style for the weather summary. also right now it is called "Item" in the settings. it should be called the
  same way it is called everywhere else."
- **WR-61 A brightness changed from outside shows on the slider.** 2026-12-11: "when the brightness gets changed from the
  outside it does not immediately reflect in the slider value in themia."
- **WR-62 Desktop icons get the Themia look back.** 2026-12-11: "sometimes when moving the desktop icons around it looses
  focus of our application and then they look like the file explorer native items, this is somewhat alright, but if i go
  back onto the desktop it never changes back to the themia native look."
- **WR-63 The timer widgets may have a base design of their own.** 2026-12-11, shown three variants of where the
  controls go on the bases and asked which: "you dont have to follow the perfect base design, you may also create a new
  base design for these types of widgets or multiple base designs."
- **WR-64 The timer widgets' buttons sit at the right edge.** 2026-12-11, shown the five timer widgets on the bases:
  "the buttons generally should be all the way on the right side, for the views where it makes sense."
- **WR-65 The timer widgets' progress bar is at the bottom, across the whole width.** 2026-12-11, same pictures: "the
  progress bars for these widgets should be on the bottom and span the whole width."
- **WR-66 The pomodoro's bar at the bottom still shows its segments.** 2026-12-11, after WR-65: "for the pomodoro timer it
  should still show the individual segments on the bottom if you dont do that already"
- **WR-67 A row's buttons stand on the time's row, at the far right.** 2026-12-11, shown the timers with WR-64..66: "the
  buttons for the focus widget should not be on the row under the time. they should be on the same row as the time all
  the way on the right side."; then "same for stopwatch and the other widgets that use the same base"; then "it should be
  like the focus session one does it."
- **WR-68 A tile has one button, at its top right.** 2026-12-11, of the timers' tiles: "in the tile view there should just be
  one button, it should be placed on the topright"
- **WR-69 At most three buttons; the rest in the right-click menu.** 2026-12-11, same pass: "you can also remove some of the
  unimportant buttons and move them into the right click context menu. i would say max should be 3 buttons."
- **WR-70 A row's buttons are one size.** 2026-12-11, shown the timers' rows with a text button beside smaller icon
  buttons: "the buttons dont have the same size (e.g. start and the icon buttons. they shoudl have the same size)"
- **WR-71 The timers' buttons are icon buttons.** 2026-12-11, shown the timers' rows with Start / Pause as a text button
  beside icon buttons: "start and pause should also be icon buttons"; then: "generally if possible for these widgets it
  should just be icon buttons"
- **WR-72 A smooth mode for the graphs.** 2026-12-11: "for the whole application there should be a smooth mode that can be
  enabled that smoothens out the graph movements over time. so that they dont jitter every second."
- **WR-73 The Bluetooth device widget's device is chosen.** 2026-12-11: "in the bluetooth device widget i am not able to
  select what device it should show. it only shows first one connected but i should be able to select my headphones for
  example."
- **WR-74 Style is the settings' second tab, with a preview.** 2026-12-11: "style should get an own tab in the settings
  everywhere and should show a preview of how the style would look for the specific widget. style should be the second
  tab"
- **WR-75 The screen-time widgets are cleaned up by the same rules.** 2026-12-11: "the whole screentime related widgets
  should be cleaned up with the rules i already gave you for earlier widgets as well." "remove app limit functionality"
  "hidden apps should just be a searchable list with a tick mark when the app is shown." "share of total does not do
  anything."
- **WR-76 The gauge may have its graph behind.** 2026-12-11: "gauge base style should also have the option to have the
  graph behind"
- **WR-77 A reading's item: its name with the thing in brackets, its values under it.** 2026-12-11: "for the gpu widget it
  should not show the static gpu name as description. it should show values there." "the disk widget should show the disk
  name (C:) after the Disk title in brackets" "generally speaking apply the pattern: Disk (C:/) / Metric1 12B/s - Metric2
  15B/s - etc..." (two lines: the first the title, the second the metrics)
- **WR-78 The contacts' search bar has no thick border.** 2026-12-11: "the contacts search bar should not have the thick
  white border in between itself and the widget."
- **WR-79 The gallery shows the new designs, as a nice composition.** 2026-12-12: "go ahead and update the gallery to
  include the new designs as well and just that there is a nice composition in general."
- **WR-80 Sample pictures are not AI generated.** 2026-12-12: "the images that are displayed in the album cover art for
  example should not be ai generated ones. use similar styled ones as we use for the screenshot backgrounds."
- **WR-81 Every widget's parts are options, set the same way everywhere.** 2026-12-12: "the now playing widget has
  individual customization options to show the individual buttons for example. this should implemented for all the other
  widgets where it makes sense as well." "make sure that you implement it in the same way that it is already implemented.
  with that i mean i would like the settings to actually always have the same structure, for all the configuration
  options. think of a system that we can use here, possibly one that is compile save"
- **WR-82 Desktop icons' texts never touch each other.** 2026-12-12: "the desktop icons look weird. the texts touch each
  other which should not happen."
- **WR-83 The layout stands on the visible desktop, not the whole screen.** 2026-12-12: "also fix it so that the layout is
  only for the area that is actually visible on the display. without the sidebar included. right now on both sides there
  has to be a space beacause the layout is tacked on the whole screen although it should be tacked on the visible desktop
  background only. do you understand what i mean? the layout is a little shiften on both screens in the end. never
  stretch the layout though or change the grid resolution. the location of the widgets need to be stable in every
  circumstance."
  Asked the same day whether the layout moves with the visible desktop when a sidebar hides or shows: "Yes, move with it".
- **WR-84 The System tab shows a few compositions.** 2026-12-12: "system gallery view should show a few compositions as
  well and not just every widget under an own section necessarily"
- **WR-85 A style says how a widget shows it, never what it shows.** 2026-12-12: "the screentime widget is wrong with the
  style. the style right now gives what it shows, but it should say how it shows it."
  Asked the same day where the app list goes once the style only picks a look, he chose "Own widget": screen time is the
  total alone, the app list a widget of its own, as Top processes is beside CPU.
  Asked the same day whether the habit tracker's and the week strip's styles become looks only too: "Yes, both".
- **WR-86 Every bar chart has one look.** 2026-12-12: "the screentime graph or rain graph should have the same look as the other bar charts"
- **WR-87 Screen time has the disk widget's styles.** 2026-12-12: "the screen time widget still has two different modes, the list style and the other normal style. this should not be. the screentime widget should have the same styles as the disk widget for example."
- **WR-88** *(Retired 2026-12-16 by WR-93; the code follows it until the layouts per screen size are built.)* **On a
  display of another shape, widgets fill their space and keep their shapes.** 2026-12-13: "try to make it so
  that the widgets actually fill the space and not just have an empty space on the bottom or anywhere else." "it should
  not stretch the elements in a way that their contents are distorted." "the shape of an image or icon should keep its
  aspect rati, this is what i meant? a text may be a little longer or shorter because less fits for example"
  Accepted the same day: faces of a fixed shape (clock, gauges, quick toggles) keep their shape and stand centred in their
  box.
- **WR-89 The single metrics are items of the bases.** 2026-12-14, asked "Single metrics (82 widgets such as Humidity, CPU
  temperature, Battery health). Today: a one-line row at 30 tall that turns into a big centred readout when you make it
  taller. Move them all onto the bases: the thin row by default (it looks like today's 30-tall row), row, tile or gauge by the
  Base setting, the height fixed by the base, the big scaled readout gone?": "Yes, move them".
  Asked the same day "Should the trend line keep a bare graph-only strip, as a style of its own?": "No, drop it".
  Meaning: every single metric is one item of the item bases in a style it picks, its height its base's, with no readout
  scaled to the card and no graph-only strip.
  This takes back his wish of 2026-11-21 that a metric's trend line "scale down all the way to a one or two block height"
  for the single metrics.
- **WR-90 The tile keeps its shape and grows as one.** 2026-12-14, asked "Single metrics have a tile option. When the card
  is made bigger, the tile today grows past its shape: at 900x300 the glyph is at the left and the value far right. About
  340 of the 459 audit findings come from this. Should the tile (the same for stock and stopwatch) keep its 110:100 shape
  and grow as one, or stay fixed at 110x100?": "Keep shape, grow as one" (the option read: "The card can only be made
  bigger in the 110:100 shape. Glyph, value and name grow together, like a gauge does. On stretched screens it stands
  centred.").
  Meaning: every tile, of any kind, is a face of the 110:100 shape that resizes only in that shape and scales as one (its
  glyph, value, name and subtitle together, down too to where its smallest text is 9 DIP), standing centred on stretched
  cells, so a tile is judged by WR-14 as a face that scales and its drift (WR-7), its height held taller (WR-17) and its
  readout scaled to the card (WR-89) are no breaks.
- **WR-91 Long values keep the tile layout for now.** 2026-12-14, asked "Some single metrics show words or long values:
  pollen 'None in the air' or 'Moderate', wind '14 km/h SW', 'H 13° L 6°', drive type 'Local Disk', an IP address. A
  110-wide tile cuts them ('None i…'). What should these kinds do?": "they should get the same tile layout for now".
  Meaning: a kind whose value is words or a long text keeps the one tile layout and its default value size, and its cut
  value in a tile stands until he decides otherwise.
- **WR-92 Hover lights only what a click acts on.** 2026-12-14, asked "Sun and moon times (sunrise, moonset, next full
  moon …) open nothing when clicked, so they don't light up on hover. The audit counts that as a break of 'hover lights
  the item under the pointer'. Should hover light only items that do something on click?": "Only where a click acts".
  Meaning: in every widget an item lights under the pointer only where a click on it acts, so an item that does nothing
  on a click stays unlit (this narrows WR-13).
- **WR-93** *(Retired 2026-12-23 by WR-159, with WR-94, WR-95, WR-96 and WR-98.)* **A layout is tied to a screen size; nothing is stretched.** 2026-12-16: "i think actually that in general it is
  not possible to stretch and resize all of the elements properly for different screen sizes. i think there are just too
  many edge cases to handle. can you think about how we could implement it with the idea in mind that a layout is tied to
  a screen resolution / screen size." Shown the proposal (one view holds one layout per screen size; a screen size with
  no layout shows a preview made from the nearest one, saved on the first edit there; a display that changes size,
  scale or resolution writes nothing): "yeah i like this idea. plan it".
  Meaning: a view has one layout per screen size, every display draws it at zoom 1 on square cells, and no widget is
  drawn stretched to another screen's shape (this retires WR-88).
- **WR-94 A layout holds positions and sizes, nothing else.** 2026-12-16: "the different layouts for the different sizes
  should basically just hold the widgets positions and sizes, thats it."
  Meaning: which widgets a view has, their settings and their look are the view's, once; a layout says only where each
  stands and how large on its screen size.
- **WR-95 A widget added on one screen size is placed on every layout.** 2026-12-16, on the proposal's line "Widget added
  on another screen size: not shown on this saved layout until you place it": "but here it should place it everywhere,
  just approximate".
  Meaning: a new widget gets a box on every saved layout of its view, at about the same place, never left unplaced.
- **WR-96 A deleted widget is deleted from every layout.** 2026-12-16: "also when you delete it should be deleted from
  all the layouts".
- **WR-97 Nothing stands off the grid.** 2026-12-16: "make sure in general, i noticed that sometimes the grid or the
  widgets slightly move a few pixels and are not aligned with the grid anymore. i dont know why, but it should not
  happen."
  Meaning: every widget edge is on a grid line at all times, and the grid that is drawn and the widgets never disagree
  by a pixel.
- **WR-98 The ready-made views are made for the first screen that shows them.** 2026-12-16, asked "First start on a new
  PC: make the ready-made views for that screen's size?" (the other choice: kept as a saved 2560 x 1440 layout that other
  screens preview): "Yes, for its screen".
  Meaning: the first-run Home and Work views are fitted to the display that first shows them and saved as that screen
  size's layout, their only one; no layout of the design's own size is left behind.
- **WR-99 The gauge base goes smaller.** 2026-12-16: "also allow the gauge base widgets to be made smaller (like cpu
  gauge)". Asked 2026-12-16 "On a small gauge, may the name line go once it is too small to read?": "Yes, drop the
  name".
  Built: every gauge scales as one down to where its value is still read (the value at 9 DIP, a glyph before it at 12);
  the name line under the value is not drawn while it would be under 9 DIP. This is his exception to WR-18 for the
  gauge's name line. A gauge with controls keeps its least.
- **WR-100 The value takes a warning segment's colour.** 2026-12-16: "also show the value in the gauge color if it is in
  a special segment like the yellow or red segment. dont show it in primary color when it is in the normal range".
  WR-43 stays: each part of the arc is drawn in its own segment's colour.
- **WR-101 Every widget moves to a similar design; a new base where none fits.** 2026-12-16, asked "Music (now
  playing): move it onto the bases too, or keep its own design?": "well you should basically move all to a similar
  design. but obviously if you think you can also create a new base / new base designs if they are too different so
  nothing would make sense".
  Meaning: no widget keeps a design of its own because it was left out. One whose content none of the bases can carry
  gets a new base (a base as WR-25 and after say it), made to look like the others; it is not bent onto a base that
  makes no sense for it. The question was about the now playing widget, which the reset of 2026-11-22 (WR-16) had left
  on its own layout: it moves too.
  2026-12-17, shown now playing's Side cover and Strip on the row item and the thin row beside their own layouts
  (the row Side 60 tall with a 36 cover and 695 wide at its natural, against 400 x 88 with a 64 cover; the Strip 30
  tall against 52) and asked "take the row versions, or keep the old layouts?": "Take the rows". The two styles stay
  on the item bases; their own layouts are not kept as a base.
  What he was shown of the move and said, each a picture of real renders with one question:
  - 2026-12-16, "Clock and Date on the bases as in the sheet: keep them like this?": "Looks good".
  - 2026-12-16, "Gauge as in the sheet (smaller sizes, value colour): keep it like this?": "Looks good".
  - 2026-12-16, "Toggle and power tile: keep your November button, or the reading-tile look on the right?": "Keep
    my button". The quick toggles' and the power buttons' Tile and Round styles keep his button, a base of its own
    (the button); they are not moved onto the reading tile. Their Switch and Thin row styles are the thin row.
  - 2026-12-16, "Volume and brightness as in the picture (Row, Thin row, Tile; Thin row as default): keep them?":
    "Looks good".
  - 2026-12-16, "Toggles and quote as in the two pictures: keep them?": "Looks good".
  - 2026-12-17, "Picture base, mixer, rain and sun as in the three pictures: keep them?" (the picture base bare in
    dark and light: a picture edge to edge, its chip, an item over a scrim at its foot or under it, a hover item; the
    mixer's apps as thin rows with no percent and the mute at the row's end; rain and sun on the metric bases):
    "Looks good".
  - 2026-12-17, "Now playing Stacked and Full art on the picture base: keep them?" (each beside its own layout: the
    cover edge to edge with the Side's row under it or over its foot, the row keeping its size while only the cover
    grows; the natural 383 x 443 and 383 x 383 against 244 x 320 and 300 x 224; at the least the cover whole,
    156 x 216 and 156 x 156): "Looks good".
  - 2026-12-17, "Habit history: keep today's grids, or take the single-metric version?" (its grids of days beside
    the same habits as one single metric, the periods as the bars of the metric's graph, with no cell to click and no
    view link): "Keep the grids". The habit history keeps its grids; it is not moved onto the metric bases, and the
    single-metric version is not built in.
- **WR-102 A row's parts may go as it gets narrow.** 2026-12-17, after the audit of the reworked widgets, shown now
  playing's Side at 220 wide without the artist, the times, previous and next (all of it needs 695), the volume's thin
  row at its least without its name and the video stream at its least without its resolution and rate, and asked "May
  parts go when a row gets narrow, as on sheet B?": "Yes, as built".
  Meaning: on the row item and the thin row a part may give way as the card gets narrower, in the order its kind
  states (now playing: the times, then previous and next; a thin row's name; a foot row's detail), and it is back when
  the card is wider. This is his exception to WR-18 for a row's parts by its width; nothing goes with the height, and
  no part moves to another place.
- **WR-103 A gauge with web data stays at 130 x 100.** 2026-12-17, after the same audit, shown the CPU gauge going down
  to 70 x 60, the UV gauge stopping at 130 x 100 ("same for humidity, cloud cover, air index, countdown") and its error
  message with Retry at that size ("Why it stops there: its error message with Retry needs that room"), and asked
  "Gauges with web data: as small as the CPU gauge, or stay at 130 x 100 as on sheet A?": "Keep 130 x 100".
  Meaning: a gauge of a kind that can show the message with its button is never made smaller than where that message
  stands (130 x 100); WR-99's smaller gauge is for the kinds that never show it (the meters). He was told in the audit's
  report that the same hold keeps such a kind's tile at 110 x 100; he did not speak of the tile.
- **WR-104 No shortcut arrow on a desktop icon.** 2026-12-17, unasked, after the design-system move was installed: "also
  dont show the shortcut icon on the bottom left in any of the views. it does not look good."
  Meaning: a desktop icon never draws the shell's shortcut arrow, in every icon layout and everywhere a desktop icon is
  drawn (the desktop, a fence, the gallery's Not on view tab, a move's picture). This is his exception to "without
  noticing a difference to normal windows" (2026-11-19). My reading, not his words: "views" is every layout and place an
  icon is drawn; the overlays he did not name (a share, a sync engine's state) stay.
- **WR-105 Desktop icons have styles to pick.** 2026-12-17, in the same message: "for desktop icons there should also be
  multiple styles that you can select. for example one where there is only the icon."
  Open the day it was said: the desktop's one icon layout ([S-13970], his words of 2026-11-19: "the layout type is the
  same for all widgets on the whole deskop, the fences should respect it too") already offers Text below, Text beside and
  Icons only, on the General page and the desktop's View menu, never on an icon's own page. Asked whether he means that
  setting, one per view, or one per icon; nothing is built for this rule until he says.
  Answered 2026-12-26: "the desktop icon style/size/etc should be scoped per view and not global" ([S-24430]).
- **WR-106 An account's categories can be switched off one by one.** 2026-12-17, unasked, after he signed in to his
  Microsoft account on the new build: "for every account you should be able to switch off the sync of individual
  categories like mail calendar contacts or tasks for example."
  Meaning: every account has a switch per category it offers (mail, calendar, contacts, tasks); a category switched off
  is not synced for that account, and no widget shows that account's data of it. My reading, not his words: the switches
  stand in the account's card on the Accounts page, where an account is set; every category is on for a new account.
- **WR-107 An account widget shows every account by default.** 2026-12-17, in his next message: "default for all the
  widgets like mail or contacts should be to show data from all the accounts"
  Meaning: a widget of account data (mail, calendar, contacts, tasks) reads every account that offers its data until
  accounts are picked on its page; a newly added account shows in it without a step. My reading, not his words: "all
  the widgets like mail or contacts" is every kind that reads accounts, the Tasks widget too, which read one account.
  The Tasks widget, 2026-12-17, later: asked "Should the Tasks widget show every account as proposed above (merged
  default lists, list name on each row, "Add to" account on its page), or stay on one account?", he answered: "Yes, as
  proposed". The proposal he said yes to, my words: with no account picked, each account's default list, merged into
  one list, sorted by due date, the list's name small on each row; a typed new task goes to one account, set on the
  widget's page ("Add to"), the first account by default; picking one account and list works as before.
- **WR-108 A list widget has the fence's header, and its search is in the header.** 2026-12-17, in his next message:
  "the contacts should have the same design as the fences, they should have a header as the fences do, then there
  should be the search icon on the right which turns the header into the search input." "same with search for fences
  and folder portals." "implement the same for the email and task as well."
  Meaning: Contacts, Email and Tasks get the header a fence has; a search icon stands at the header's right end and
  turns the header into the search input. A fence's and a folder portal's search is that same icon in their header.
  This is his exception, for these kinds, to "no card header" (2026-11-16). My reading, not his words: the header is
  the kind's own row, as the fence's is, not a row the card draws; the search box these kinds had in their content goes.
  The build, 2026-12-17, later: shown the five kinds' renders (at rest, search open, light theme) and asked "Is the
  header with search good as built on the five kinds (titles, double-click rename, magnifier stays), or should something
  change?", he answered: "Yes, as built". What was built, my words: the title is Contacts' "Contacts" and Email's "Mail"
  (each renamed on the widget and stored there), Tasks' the name of the list shown, the folder's its folder's name, the
  fence's its name; a title is renamed by a double-click (a task list's rename renames the list itself; a folder's title is
  not renamed); the search icon stays the magnifier while the search is open. *(Changed 2026-12-22 by WR-137: while searching it is the cross.)*
- **WR-109 No mascot widget, no spacer widget.** 2026-12-17, unasked, while the batch of WR-104..108 was being checked:
  "remove the mascotts as widgets, remove the spacer widget"
  Meaning: the mascots (the Character widget, its two characters Mochi and Bolt) are no widget any more, and the spacer
  widget goes. My reading, not his words: no widget is named a spacer; the one widget that shows nothing but a line to set
  things apart is the Elements' Divider ("A thin line across or down"), so the Divider is taken as the spacer. Put to him
  the same day; if he meant another widget, the Divider comes back.
- **WR-110 The add row sticks to the card's foot.** 2026-12-17, unasked, the evening the batch of WR-104..109 was
  installed: "add task should be sticked to the bottom."
  Meaning: the task list's add row ("Add a task") stands on the card's foot at every size and with any number of rows,
  never right under the last row with room left under it; the rows stand between the head and it. My reading, not his
  words: it holds for every list that has an add row, not the task list alone.
- **WR-111 The add row's input keeps the row's type.** 2026-12-17, in the same message: "the add task button input field
  changes the font type when clicked"
  Meaning: the text box that opens in place of "Add a task" is set in the type of the words it stands in for (family,
  size, weight, line), so the row does not change its look when it is clicked. My reading, not his words: the same
  holds for every inline box (a rename, a title, a search); the fault he saw is the add row's. Measured 2026-12-18 in his
  design (the default font, 150 %): face, size and colour were the words' already; what changed on the click was the
  words ("Task name" for "Add a task") and their line (2 DIP higher, back down on the first letter). My reading: that is
  what he saw, so the empty box now says the row's own words where they stood. Not confirmed by him.
- **WR-112 The task widget never opens the service's web page.** 2026-12-17, in the same message: "when using the tasks
  widget i dont want you to open the microsoft todo webpage in any case for example."
  Meaning: nothing done in the Tasks widget (a click on the card or on a row, a double-click, a key) opens Microsoft To Do
  in the browser, and no other task service's page either. 2026-12-18, asked "Should mail, calendar, contacts and
  meetings also stop opening their service's web page on a click?": "tasks only." (the others: WR-113).
- **WR-113 An account widget opens its page or app from the item clicked, not from anywhere on the card.** 2026-12-18,
  in the same answer: "but the others should only open the webpage or app when you click the item itself like an email
  or meeting entry, not just anywhere."
  Meaning: in the mail, calendar, contacts and meetings widgets a click on an item (an email, a meeting, an event, a
  person) does what that item's click does; a click anywhere else on the card (its head, the room under the last item,
  a message, the face with nothing to show) opens nothing. Not asked and left as they are: an item's menu lines and the
  other widgets whose card opens what it is about (the meters' Task Manager, a drive's folder, the weather's forecast).
- **WR-114 How compact a list is has its own menu under the style.** 2026-12-22, unasked, as the first of four points
  "for contacts and related lists:": "-how compact a style is should be its own menu under the style if applicable"
  Meaning: the style picker no longer holds the density as styles of its own (Dense list, List, Compact list); where a
  style comes in several densities, Density is its own line under the style. My reading, not his words: "under the
  style" is the Style tab, right under the looks; "if applicable" is a list of rows (a grid has a size instead, a table
  one row height).
- **WR-115 Style and Appearance want better names in the settings.** 2026-12-22, the second point: "-how could we rename
  style and appearance to be more fitting in settings?"
  Answered the same day, of the names proposed: "content layout appearance is better. use this." and, asked whether the
  three tabs are then Content, Layout and Appearance: "2. yes"
  Meaning: the selection's page has the tabs **Content** (was Settings), **Layout** (was Style) and **Appearance**, for
  every widget. WR-74's Style tab is the Layout tab.
- **WR-116 A grid's items are the size of desktop icons, with their size selector.** 2026-12-22, the third point: "-the
  grid items should be redesigned, the should have the same size as the desktop icons (including the size selector that
  the ones on the desktop have as well)"
  Meaning: an item in a grid stands in the desktop icon's cell, and the grid has the desktop's size choice (Small, Medium,
  Large). My reading, not his words: the size is the widget's own setting, not the desktop's one size.
- **WR-117 A list picks its kind first, then its item style.** 2026-12-22, the fourth point: "-actually, for the list
  items first you should select what kind of list: e.g. List, Grid, Table, Vertical List, and then you should be able to
  select the item style, like Icon only, etc... (or the columns that are shown for example)" and, for all four: "implement
  this for the contacts only first. so that i can take a look and see how it is."
  Meaning: the first choice is the kind of list; what an item of that kind looks like is chosen after it (a grid's Icon
  only, a table's columns). Asked what "Vertical List" is beside "List", he said the same day: "1. i meant horizontal
  list." So the kinds are List, Horizontal list, Grid and Table. He has looked at Contacts; every list follows (WR-122).
  My reading, not his words: a Horizontal list is one line of the grid's icon cells, left to right, with the grid's item
  style and item size.
- **WR-118 A header over items with a gap runs edge to edge.** 2026-12-22, while the four points were being built: "the
  header is also off when there is a space in the items. then the header should go edge to edge without any padding"
  Meaning: where a list's items stand apart (the gap between items is on, each item a card of its own), the header has
  no side padding: its title begins on the card's left edge, its search icon ends on the right edge and its line runs
  from edge to edge, in line with the items' cards. My reading, not his words: without the gap the header keeps its
  inset, as the fence's has. Confirmed as built the same day, asked whether the header should be a card instead: "3. no it
  looks good how it is now in the contacts widget"
- **WR-119 "Icon size" is called "Item size".** 2026-12-22, of the Contacts page: "the style tab: Icon size should be Item
  Size."
  Meaning: the line that sets how large a grid's (and a horizontal list's) items are reads "Item size", in every widget.
- **WR-120 The kind of list is chosen from a dropdown.** 2026-12-22: "the list type should also be in a dropdown
  selectable."
  Meaning: a list widget's kind (WR-117) is a dropdown line, "List type". My reading, not his words: it takes the place of
  the picture cards for list widgets, one path and not two, and is the first line of the Layout tab; a list with one kind
  has no such line; a widget that is no list keeps its picture cards.
- **WR-121 The gap is set on the Layout tab.** 2026-12-22: "the gap configuration should also go into the style tab."
  Meaning: "Gap between items" stands on the Layout tab, not on Content. My reading, not his words: last there, after the
  lines of the kind of list chosen. *(Superseded the same day by WR-127, never built: the gap setting goes, a selector
  takes its place.)*
- **WR-122 Every list widget has this structure.** 2026-12-22: "now go ahead and apply this to all the other list widgets
  as well." and, asked whether mail, notifications and tasks get the same: "4. yes"
  Meaning: WR-114 and WR-117..WR-121 hold for every widget that lists items, not for Contacts alone. My reading, not his
  words: a widget offers the kinds and lines its items can be drawn in, through one shared path.
- **WR-123 Fences have this structure and their own item size and style.** 2026-12-22: "fences should also get this
  structure." and "fences themselves should not follow the desktop icon size or style anymore. they should have their own."
  Meaning: a fence's Layout tab is a list's (WR-122), and a fence keeps its own item size and item style; the desktop's
  icon size and layout no longer reach into it.
- **WR-124 No setting for how many rows or items a list shows.** 2026-12-22, looking at Contacts: "the settings like Rows
  and People in contacts > settings, should be removed. people should always all be shown, the amount visible is always
  just dictated by the size of the container/widget."
  Meaning: a list holds all its items, and its size alone decides how many are visible. My reading, not his words: this
  holds for every list widget, not only for Contacts, which he named; a new widget starts at a fixed size of its kind.
  The same day, about the RSS widget's Articles setting (5 to 50): "could we also remove the article setting and then do
  infinite scroll by fetching more? if not reliably possible keep the articles."
  Meaning: the Articles setting goes when the list can go on without it. As built: a feed is one document of its newest
  items and its format has no reliable paging, so older articles cannot be fetched; the list holds everything the
  feeds' documents give and scrolls, and the setting is gone. My reading, not his words: he asked to keep the setting
  if fetching more is not reliable; removing it needs no fetching, so it went. His to reverse.
- **WR-125 Choosing the accounts is the same everywhere.** 2026-12-22, the second paragraph: "to select from which accounts
  to show what you should do that similarly everywhere. mail, contacts, tasks, etc. think of a system to do it and
  implement it in one component to reuse for all of the account related widgets. right now they look too different from
  each other."
  Meaning: one shared accounts component, in the same place with the same look, in every account widget: mail, contacts,
  tasks, calendar, meetings.
- **WR-126 A widget with a transparent background keeps no padding.** 2026-12-22: "the clock widget does not respect the no
  padding rule when showing with transparent background yet."
  Meaning: without a card behind it, a widget's content reaches the card's edges; the clock's did not. My reading, not his
  words: this holds for every widget.
- **WR-127 One selector, Card or Transparent, on every widget.** 2026-12-22, right after WR-126: "into the styles for the
  clock you should add the possibility to select card or with the background as style. the same selector should actually be
  added to the other list widgets as well. it should replace the block gap setting, when it is shown as transparent or
  however we want to call it it should be the same as when we show it with a 1 block gap today." and "this setting should
  basically be added to all the widgets."
  Meaning: every widget has one selector (on the Appearance tab since WR-248), Card or Transparent. In a list it replaces the gap setting, and
  Transparent there is what a gap of one block is today: each item its own card, one block apart. My reading, not his
  words: "card or with the background" means with the card's background or without it. The words Card and Transparent are
  provisional: he said "transparent or however we want to call it".
- **WR-128 Every settings input is one reusable component, and a rich one.** 2026-12-22, with two pictures of the General
  page: "some of the inputs are just different or have different indentations even though they are the same.
  also the inputs are not always rich and well designed. for example in Countdown widget the time and date have to be
  entered manually without having the option of a date selector or time selector. this should not be." and "also these
  inputs should then be reused everywhere properly. right now many of the inputs look different. you should combati this by
  creating reusable components and use them instead of implementing it new everywhere. do this for all the settings inputs.
  all of them. the widget ones, but also the ones that appear in appearance, views, accounts, etc. if possible create a
  test that ensures that all of them use reusable components."
  Meaning: one set of input components draws every setting, a widget's and the app's pages' alike (General, Accounts,
  Display, Views, Appearance); the same kind of input looks the same and stands at the same indent wherever it is. A date
  is picked in a date selector and a time in a time selector. A test fails on a settings input built outside the set.
  One sentence of that message broke off, "when a dropdown component": nothing is read into it; asked the same day what
  it was to say: "dont know anymore".
- **WR-129 A value you change is a slider with steps; a child section is indented.** 2026-12-22, of the first picture
  (General, the updates, today the tab Updates: Weather and Stocks, each a list of options from "Every minute" to "Every 2 hours", standing at
  the card's left edge): "the first image i added there these should be sliders with the steps, for example with the
  different values, because it is a value that you change. they should also be properly indented because they are in a
  child section."
  Meaning: such a setting is a slider whose stops are its values, and what stands inside a section is indented under it.
  My reading, not his words: this holds for every setting that picks one of an ordered row of amounts (how often, how
  long, how many, how large), not for a choice among things that have no order (a folder, a format, a kind of list).
- **WR-130 "Windows", not "Default", and no link to Windows' regional settings.** 2026-12-22, of the second picture
  (General, Time format: "Default (24-hour)", "12-hour", "24-hour"): "default should be named Windows or similar. dont show
  the link to windows regional settings."
  Meaning: the option that follows Windows says so by name. My reading, not his words: on every setting that has such an
  option (time format, start of week, the units), and it keeps saying what Windows gives now, "Windows (24-hour)".
- **WR-131 The General page has tabs, open sections and a Versions tab.** 2026-12-22: "the general settings should get tabs
  as well and expand the individual sections more then."; "remove texts like these: How often widgets ask online services.
  Refresh on a widget asks at once"; "dont show weather source in general settings."; "support and privacy policy should be
  their own two entries"; "there should also be a versions tab which has all the version notes and changelog."
  Meaning: the General page is split into tabs as a widget's page is, its sections stand open on their tab and not folded
  into one another; a text that only explains a section goes; the weather's source is not shown there; Support and Privacy
  policy are two entries; one tab, Versions, holds every version's notes.
- **WR-132 The settings are cleaned up.** 2026-12-22: "generally if i look at the settings it is a little bit of a mess. can
  you generally clean it up, mostly in terms of structure and standardized components. remove the clutter and the unused
  settings items."
- **WR-133 A stock shows its holding as the main entry, the price smaller, never two rows.** 2026-12-22: "the stock widget
  should show its holdings as the main entry and then the price somewhere smaller. it should not show two rows in any of
  the cases. it looks very bad. e.g. graph behind or graph below."
  Meaning: a stock with shares owned is one item in every style; what is held is its main reading and the price stands
  smaller in the same item, never as a second item over or under it. My reading, not his words: the extended-hours print
  is no row of its own either, and a stock without shares owned keeps its price as the main reading.
- **WR-134 A graph of two values shows them in two shades.** 2026-12-22: "the disk graph should show the read and write in
  differnet shades for example so that you can actually see them. same for other graphs that show two values combined."
  Meaning: where one graph draws two readings (the disk's read and write, the network's two directions, any other pair),
  each has its own shade so both can be told apart.
- **WR-135 A graph's bars keep their width from the first sample.** 2026-12-22: "the disk graph for example when it is
  empty at the beginning the bars are way to wide and overlap."
  Meaning: a graph that has only a few samples yet draws them as wide as they are when its span is full; bars never
  overlap. My reading, not his words: "for example" makes it every graph drawn as bars, not the disk's alone.
- **WR-136 A setting never does nothing; the settings follow one another.** 2026-12-22: "when having the transparent style
  selected in the stock widget for example then you should also not have the ability to select the background color
  anymore." and "this is also something that i want you to look over in general, the settings should neven not do
  something. the settings should change based on what other settings are selected. in this case for the transparent style
  for example the background color gets irrelevant so it should also not be shown / greyed out depending on what makes
  sense. make sure this is properly done with all the widgets."
  Meaning: a setting that has no effect under what the other settings say is not offered: hidden or greyed out, whichever
  makes sense in its place. A widget set to Transparent offers no background colour. Every widget's settings are gone
  through for this.
- **WR-137 The search icon becomes the cross while searching.** 2026-12-22: "the search icon should change its appearance
  when searching, then it should become the cross to clear / cancel search"
  Meaning: a head that is searching shows the cross where its search icon stands; pressing it clears the search and ends
  it, and the icon is the search icon again. My reading, not his words: said of the head's search (the fence, the folder,
  contacts, mail, tasks); one press ends the search whether or not something was typed.
- **WR-138 The Displays page is restructured.** 2026-12-22, with a picture of the Displays page (one display's card open:
  View, Show Themia here and Widget scale as plain rows; then a row "View bar" with an icon and five rows indented under it;
  then a row "Views" with an icon, "All views" indented under it and the views Home and Work with icons at another
  indent): "display settings are also very convoluted and not nicely structured:"
  Meaning: the page is laid out anew with the shared components of WR-128, one indent for one level, its parts told apart
  clearly. My reading, not his words: what he points at is the three indents in one card, the headings that look like
  rows, and the views standing in another column than their neighbours.
- **WR-139 Mail's preview is one of the things each item shows.** 2026-12-22, of the Mail widget's Layout tab (a card
  "Each item shows" and under it a card "Details" holding "Preview"): "for the mail the Details preview should go into
  the each item shows section."
  Meaning: the Preview switch stands in "Each item shows" with the item's other parts; Mail has no Details card for it.
- **WR-140 The Background setting comes first.** 2026-12-22: "the background setting should the the first."
  Meaning: Card or Transparent (WR-127) is the first line of the Layout tab, not the last. *(Since WR-248 the first of Appearance.)*
- **WR-141 A head on a transparent widget has no underline.** 2026-12-22: "the header in transparent mode should not have
  the underline."
- **WR-142 Every list widget can roll up, and a rolled-up one shows an overview in its head.** 2026-12-22: "rolling up
  fences should be extended to other widgets as well, you should have the option to make all the list kind widgets
  rolluppable. make sure this feature works properly for the fence as well. (right now i cannot disable it, always
  enabled.)" and "when it is rolled up there should also be a little overview in the header that is shown, e.g. some of the
  icons of the contents, number of unread email, number of contacts. etc. number of due tasks."
  Meaning: rolling up is an option of every list widget, the fence's included, and it can be switched off. Rolled up, the
  head says in short what the widget holds: some of the icons inside, how many unread mails, contacts, due tasks.
- **WR-143 An open fence shows no count.** 2026-12-22: "the fence should not show the 1item in expanded state."
  Meaning: the count of items in a fence's head ("1 item") is not shown while the fence is open.
- **WR-144 Changing a setting keeps the widget's size.** 2026-12-22: "when changing settings the size of the widget should
  generally be kept the same. right now it changes and relayouts."
  Meaning: a card keeps the size it has when one of its settings changes. My reading, not his words: "generally" leaves
  the case where the new content cannot stand in that size at all (below its least, or an axis the content fixes): there
  the card goes to the nearest size that holds it, and no further.
- **WR-145 An icon-only fence shows no name on hover.** 2026-12-22: "when showing only the icon in the fence it should not
  show its name when hovering over."
  Meaning: in a fence whose items are icons alone, pointing at an icon brings up no tip with its name.
- **WR-146 A fence is set like every other list widget, with its own defaults.** 2026-12-22: "for the fence item
  background and item text should also be settable for example." and "as a deviation, the fence item background and text
  color is the same as the desktop ones as a default, but it should be changeable as well. the items in a fence should
  also have the 1block gap as the other list widgets have as well." and "try to make them more similar, with maybe
  differnt base settings. i want this so it makes it easier for the user and also easier in terms of that it has the same
  look and feel for the whole application."
  Meaning: a fence offers Item background and Item text like the other lists; left alone, its items look like the
  desktop's own icons. Its items stand one block apart the way the other lists' items do (WR-127). The list widgets are
  one thing with different starting settings, not different things.
- **WR-147 Notes, Calendar and Scratchpad get the list widgets' head.** 2026-12-22: "notes and calendar should get the same
  header as the list widgets." and "scratchpad should also get the header"
  Meaning: the head of WR-108 (the title bar with the search icon at its end) is drawn by these three kinds too. My
  reading, not his words: what each one's search finds (Notes: notes by name and text; Calendar: loaded events by
  subject; Scratchpad: words in its own text).
- **WR-148 Not every head has a search.** 2026-12-22: "not all of the headers have to implement search."
- **WR-149 Every list widget draws the head.** 2026-12-22: "forecast should also get the same header." and "feed should
  also get the header" and "recent files as well" and "all the lists like bluetooth devices, device batteries, drives,
  etc. should get the header." Asked whether Feed, Clipboard, Recent files, Notifications, Meetings and the device lists
  should get the same head so they can roll up (WR-142), he answered: "yes".
  Meaning: the head of WR-108 is every list widget's, not five kinds' exception.
- **WR-150 The head stands at the top or at the bottom, or is hidden.** 2026-12-22: "the position of the header should be
  changeable. options are top like now, or bottom. it should also be hideable"
- **WR-151 Recent files is designed like the Folder.** 2026-12-22: "recent files should be very similarly designed to
  folder, just showing a query of files."
- **WR-152 A widget that shows a query of files, experimental.** 2026-12-22: "add a widget with which you can show a query
  of files. like all pptx files for example. mark this as experimental. (should be shown in the gallery as
  experimental)"
- **WR-153 A Horizontal list keeps the card's size; a widget's height is never forced.** 2026-12-22, answering "Should a
  Horizontal list instead keep the card's height, with empty room under the line?": "yeah it should keep the size and
  just have the empty space beneath it. you should not try to force the widget height, worst case you have empty space
  which is fine."
  Meaning: switching a list to Horizontal list leaves the card as large as it is; the line of items stands at the top
  and the room under it stays empty. No setting change brings a card's height down to what the new content needs. This
  overrules the part of my reading under WR-144 that let a card come down on an axis the content fixes, for the height.
  My reading, not his words: a card still grows when the new content cannot stand in it at all (below its least); the
  width is left as built; a one-readout face that scales with its card (WR-17) is not meant, it has no empty room to
  leave.
- **WR-154 Reordering in a fence is smooth, with the result shown while dragging.** 2026-12-22: "reordering in the
  fences widget is not that nicely implemented at the moment. [...] reordering should be smoothly and immeadiate
  preview when dragging."
  Meaning: while an item is dragged inside a fence the other items make room at once, so the fence shows where the
  item will stand before it is dropped, and they move smoothly, not in a jump at the drop. This replaces, for the
  fence, the earlier "no preview or glide of a fence's own" (2026-11-19).
- **WR-155 An item dragged into a fence takes the fence's style.** 2026-12-22: "also when dragging an item into it it
  should properly change the style to match the one of the fence."
  Meaning: an icon that comes into a fence is drawn in that fence's item size, item style and colours, not the
  desktop's. My reading, not his words: it changes as soon as it is over the fence, while still held, and changes back
  when it is dragged out again.
- **WR-156 Every widget is resizable in every direction.** 2026-12-23: "not all of the widgets are resizable in all
  directions. therefore we created the system where the widgets get their own layout for every screen size. this system
  works sometimes but mostly has edge cases which are hard to fix." "i think the easier way forward is to make every
  widgets by rule resizable in every direction. we need to redesign some of them of course but this is something i want
  you doing now." "do this audit / redesign for all widget where it is needed / that are not scalable in all
  directions. (except for the desktop icon ones, they still have their fixed size)"
  Meaning: no kind holds an axis, a shape or a largest size; every card is made wider, narrower, taller and lower by the
  user, one cell at a time. A desktop icon keeps its fixed size. This retires WR-17 (the growth limit). My reading, not
  his words: one small least size is shared by every kind, the icons in a fence are desktop icons and keep their cells,
  and a list's repeated items keep their one size (WR-4, WR-6): it is the card that resizes freely.
- **WR-157 A style is a look, never a size; details may follow the size, as few as possible.** 2026-12-23: "the layout
  does not set the size now, the layout just gives a few different options of how a widget can look like, you may add /
  remove details depending on size, but try to keep it to a minimum."
  Meaning: choosing a style changes how a widget looks and never what sizes it can take; every style fills every size.
  A widget may leave a detail out when it is small and bring it back when it is large, in as few steps as possible.
- **WR-158 Useful when very small, little empty room when large.** 2026-12-23: "design them in a way that they still show
  useful information even when they are very very small. try to minimize empty spaces as well when they are big."
  My reading, not his words: for a card of one item this replaces the empty room under it that WR-153 allowed; a list
  with fewer items than its card holds still leaves the room under its last item empty (WR-5).
- **WR-159 No layout per screen size; a view is scaled to the screen with every widget on the grid.** 2026-12-23: "after
  that we also dont need the adaptive size system with the layouts anymore, throw all of it out. when you scale to a
  screen it should be tried so that the grid still aligns with all the widgets. i dont know how you can do that but try
  at least."
  Meaning: a view has one arrangement again. On a screen of another size it is scaled, and every widget lands on whole
  grid cells there (WR-97 stays). This retires WR-93, WR-94, WR-95, WR-96 and WR-98.
- **WR-160 A choice's options are indented alike everywhere.** 2026-12-23, with a picture of the List type card (its
  three options standing further in than the card's own label): "the indents of the select boxes are wrong at some
  places. fix everywhere."
- **WR-161 No Updates tab; the refresh settings are in the widgets, marked as global, with one row of intervals.**
  2026-12-23: "Updates tab in General settings should be removed, these settings should go into the widgets but should
  be marked as global settings somewhere. the intervalls that can be selected should be the same for all the different
  types"
- **WR-162 Appearance has tabs.** 2026-12-23: "appearance, in the global settings bar, should also get tabs"
- **WR-163 Uninstall is one entry with a button, then one system dialog.** 2026-12-23: "there should not be the also
  delete my data in form of a toggle switch when uninstalling, it should probably just ask or you should have two
  uninstall buttons." "uninstall should not be an expand section. just one entry with a button you can click. then one
  final system modal if you are sure and thats it."
- **WR-164 The Versions tab is short: every version opens and closes, and holds bullet points only.** 2026-12-23: "the
  versions tab should be kept way shorter. all versions should be expandable / collapsable, even the current one, it
  should just be a list of bullet points with the newest updates."
- **WR-165 No "earlier Themia app".** 2026-12-23: "it should not be called the earlier themia app, the versions say it
  already."
- **WR-166 In development the Pro tab shows both its contents.** 2026-12-23: "for development show the non pro tab and pro
  tab contents as well. underneath each other, so that i can debug this as well."
  2026-12-25, instead of underneath each other: "for the themia pro / not pro preview in development create two tabs
  (Licence (Free), Licence (Pro)) so that i can see how the page itself looks like".
  My reading, not his words: "development" is the unpackaged build he runs; the Store build shows the one real state.
- **WR-167 An account type shows its provider's logo.** 2026-12-23: "for the microsoft account or also other account
  types add the microsoft logo"
  My reading, not his words: a Microsoft account shows the Microsoft logo, and every other account type its own
  provider's.
- **WR-168 A stock's graph takes the colour of gain or loss.** 2026-12-23: "stock chart should change the graph color
  depending on win or loss"
- **WR-169 A setting's options stand in line with its name.** 2026-12-23, asked whether a settings row's options should
  stay one step in from the row's name or stand right under it everywhere: "they sould be inline with the name, not
  indented, but if the section is indented they should be too of course."
- **WR-170 The widgets' design: professional, no filler icons, data with a purpose, one scheme.** 2026-12-23, of the
  widgets as redesigned for free sizing: "from what i see in the designs i just dont like them. i think they dont look
  good. can you help me improve them, maybe find out what we need to make better / what we have to focus on. the design
  should be professional, icons should not just be used as fillers. the data shown needs to have a purpose. they also
  have to fit in in the whole scheme, not just every widget individually. brainstorm with me. you have a lot of
  flexibility in terms of design and creativity, given by me"
  The same evening, after seeing mock-ups in another look: "i mean all in all i liked the theming and styling of the
  widgets. just not the layout and contents inside." and "i would like you to keep the overall theme. for example i love
  how the fences and list widgets look like (to some extent, for the list widgets the items could be redesigned.) but the
  spacing between the items or widgets are already good and well though out. this should not be thrown away."
  My reading, not his words: the theme, the fences' and the lists' look and the spacing between items and between widgets
  stay; what changes is what stands inside an item or a card (which facts, their order, their sizes, which icons), and
  what a larger card shows.
  Then, the go-ahead: "go ahead and build this. do it with multiple agents, paralellize as much as possible. create
  different approaches for the designs and then grade them on what you like or not like so that you can pick the ones
  that are good. create multiple ideas and then pick the best ones for every widget. work on your own now"
- **WR-171 Design rules in place of shared bases, the list widgets excepted.** 2026-12-23: "the idea with the base style
  should be forgotten as well. (except for the list widget ones.) but it should be realized more by having design rules
  that all of the widgets adhere too, not all have to have the same layout on all levels though."
  Supersedes WR-101 and the 2026-12-16 move of every widget onto the bases, for every kind that is not a list.
- **WR-172 The system readings get the lists' title bar.** 2026-12-23: "cpu gpu and these similar widgets can also get a
  header again, the same as the list widgets and similar ones have"
- **WR-173 A style exists only where it makes sense and differs enough.** 2026-12-23: "you can leave out types / styles
  as you may. you dont have to implement all of them. they should just be there if they make sense and are different
  enougth."
- **WR-174 List items: more in them, equal side paddings, an icon never the part that grows most.** 2026-12-23: "most
  of the list items i like. but for the contact ones for example there is just not enough information density in them.
  also the paddings on the sides are not equal everywhere as well so it look off to some extent. here it is the items
  themselves that maybe should get an overhaul. also the icons are just very large when you have large items, the icon
  is basically the thing that scales the most, which i dont like."
- **WR-175 An icon version of a widget, where it makes sense.** 2026-12-23: "for all the widgets where it makes sense
  i also want you to create a version that is and behaves like a dekstop icon, transparent per default, and can be
  moved, fenced, deleted like a desktop icon. for example for a device like headphones ir drives i want this feature."
  The same day, to the reading "picture and name under it, no card by default, on the icon grid, selected, dragged,
  dropped into a fence and deleted like any icon, live (headphones: connected and battery, a drive: free space), a
  click does the thing's main action": "this is what i meant. they should also be selectable in the same way.
  placeable in fences as well, not resizable etc. behaviour like a desktop without opening a file or folder. but
  showing data about a drive and open it for example."
- **WR-176 One text size at one size.** 2026-12-25, of the system widgets: "for the same size the texts in all the widgets should be
  the same size as well." And: "the spacing should be the same".
- **WR-177 The system widgets' headings are the lists'.** 2026-12-25: "headings should also be the same ones that the other widgets like
  email and contacts have."
- **WR-178 The chart is a bar chart in a space of its own.** 2026-12-25: first "the graph should be behind the text and it should be a bar
  chart", from edge to edge; the same day "there should not be a graph in background layout anymore. i dont like how it looks.", "the bars
  should not have the filled background" and "the bar chart should get the same spacing as the bar layout or the gauge". And "in
  the bar charts one bar should represent one update. right now the newest bar is updated multiple times".
- **WR-179 The gauge.** 2026-12-25: "there should be a gauge layout as well, same rules here." Of its shape: "change the design so that it
  uses up the whole space in all the aspect ratios? for example by making the gauge not round but go on the left edge up and then on the top
  edge and then on the right edge down again, then a little radius on the corners as well", "it should still be fat like the current gauge
  and should still have proper spacing on the sides." And "the gauge does not have the correct padding in all sizes."
- **WR-180 Bigger is not more.** 2026-12-25: "there should not be more and more information when shown bigger. visually it should look filled
  but we do that by having the gauge or also having the graph that fills the remaining space."
- **WR-181 System widgets are simple.** 2026-12-25: "the system widgets should also be designed in a simple way. show minimal information as
  well. no bloat."
- **WR-182 The graph never goes over the header.** 2026-12-25: "the graph when showing behind the text should not clip / go over to the header."
- **WR-184 Two directions are one.** 2026-12-25: "network up and down should be combined in the gauge view, now two different gauges", "the
  network bars should also be combined, not shown underneath each other. same for the network gauge".
- **WR-185 The individual processors.** 2026-12-25: "for the cpu there should be the option to show the individual processors".
- **WR-186 Regions.** 2026-12-25: "there should also be regions in the gauge as we already had it as well. the same for the graphs as well,
  there the area should get the color when the value is over it, but only the part that is over it / in this defined region." Of the empty track,
  the same day: "the segments in a gauage or progress bar for system widgets should only be shown when the value is there, not all the time.", "they
  should not be color filled at least. i think the division should stay".
- **WR-187 The header says the values, the body is the graph.** 2026-12-25: "when the header is shown only the graph should be shown as the
  body of the widget", "the information (like percent or up and download) should then be shown on the right side in the header", "remove the
  shown metrics from the center of the gauge again", and "when the header is hidden it should only show the graph, not additional information." Of every size: "in some of the sizes it still shows
  the text in the center of the gauge or on top of the bar / bar chart. this should not be."
- **WR-188 The bar style.** 2026-12-25: "a bar style should also be implemented for the system widgets, with sections as well."
- **WR-189 A changing value moves no text.** 2026-12-25: "if there are multiple metrics like read and write shown on the topright you should try
  to keep the text from layout shifting when the values updates. maybe give the values fixed amount of space that they maximally need."
- **WR-190 Rolling up is off until switched on, and nothing opens under the pointer.** 2026-12-25: "rollup possibility should not be enabled for
  every widget. additionally the hover over to show functionality should be removed because it does not work properly."
  Meaning: no new widget rolls up, a fence neither; the option stays. A rolled-up widget opens by a click, its menu or its search.
- **WR-191 Stock and now playing look like the system widgets.** 2026-12-25: "but i really like how the new system widgets look like. now i
  want you to apply the same style / design rules to the stock widget and to the now playing widget." and "now playing should also get a the
  same header as the others, optionally". Meaning: WR-176..WR-189 hold for both: the title bar says the values, the graph, or the cover and the
  progress bar, fill the body with the same margins, nothing is written on them, and a larger card says nothing more. WR-133, WR-168 and
  the buttons at the right of the texts stay.
- **WR-192 The quick toggle has four layouts.** 2026-12-25, shown five numbered drawings beside the look of that day (1 the whole card lights up, 2 a
  title bar and a button filling the rest, 3 one button with icon and name in it, 4 a title bar and a large switch, 5 icon and name over a light bar):
  "i like multiple of them, make them into different layouts then: 1, 2, 4, 5". They replace the round button and the small switch. In 1 the accent
  fills the whole card while on, which the 2026-12-23 change had taken away.
- **WR-194 The small widgets follow the same design.** 2026-12-25, shown pictures of the Recycle Bin, Clipboard, Notifications, Quote, Text, Header and
  Icon: "all as recommended". Meaning: the Recycle Bin is a thick bar like a drive's, without a list; Clipboard and Notifications are the same rows at every
  size, down to a small card, and Notifications has a one-line density in place of its table; a quote's author and a text's first line are the title bar
  and the words fill the card; a header is a title bar's text until its card is higher; an icon fills its card. The contact card was not among them.
- **WR-195 Volume, brightness, the mixer, the visualizer, the gallery and the video stream look like the system widgets.** 2026-12-25: "All
  recommended", asked with pictures of each. Meaning, as those pictures showed: volume and brightness are the title bar with the percentage and one
  thick bar that is dragged, the mute beside the volume's; no outputs, apps, other screens, battery or night light on them. The mixer's rows are
  the app's icon, thick bar and mute, without a word for the state (2026-12-26: "the mixer should not show the names of the applications on the left,
  it should only show their icons"). The visualizer's title bar is the song and the artist, its body the graph alone. The gallery and
  the video stream have the optional title bar with their name, place or state and their buttons; the pictures are framed under it, and nothing is ever
  on a picture. Without the title bar the picture has the card to its edges. Later that day: "for the sliders, the sliders should show an icon of what
  they change": the sun before the brightness's bar, the speaker before the volume's, whether or not it can be pressed.
- **WR-193 How drives, batteries, Bluetooth and adapters are drawn.** 2026-12-25: "a drives widget should not show a graph at the bottom. the others
  also not." Of the pictures: "without the item background", of one Bluetooth device "move the icon to the header so that the charge is the full
  body". Then the choice, the first of each a new widget's: "Drives: Cells with bar, One line, bar in the middle, Standing bar first, Columns, Table",
  "Device batteries: Columns, Standing bar first, Cells with bar, Table, One line, bar in the middle", "Bluetooth devices: Columns, Cells with bar, One
  line, bar in the middle, Standing bar first, Table", "Top processes: As today", "Network adapters: Chart beside the name, Charts side by side",
  "One Bluetooth device: Bar fills the card, Fills from below, Gauge".
- **WR-196 The calendars look like the system widgets.** 2026-12-25, on pictures of every calendar by the system widgets' rules: "the year one
  should be kept more like it is now. meeting should be removed completely and its functionality should be put into the normal day widget
  next meeting should not show the thick progress bar on the bottom other than that build as recommended". Meaning: WR-176..WR-189 hold for the
  agenda, the day, the week, the week strip, the year and the next meeting: the title bar says the period and one figure, the graph or the list
  fills the body, nothing is written on it, a larger card says nothing more. The day is a timeline with Join, and takes the place of the
  list of meetings; the week is blocks or With names; the strip is a bar chart; the year stays its small months. The month was not part of it.
  Of the week the same day: "the week calendar got a little bit too simplistic, i would still like it to show the time and the name of the events",
  "the week should show a define day time range that you can configure / set in the settings. like from 8 to 12 in the evening", "the days should nit
  light up when hovering over, this looks bad in this case. and you should be able to set the days that are shown". Meaning: a new week has every
  event's start and name, 8 to midnight; its hours and its days are settings; its days take no hover fill, its events do.
  Of the day the same day: "the day Widgets Bar layout should be removed.", "the day widgets timeline view should be improved, it does not fit the other
  list style widgets that well at the moment. it should be more closely designed to those ones." Meaning: the day is one list, the agenda's rows with the
  time before each.
  Of the next meeting the same day: "next meeting should be called next event and its layout should be improved to show notes and stuff in the body as well
  and not just the time. the time should be moved to the header." Meaning: the title bar says when, the body its name, where, who, the notes and Join; a larger
  card has more lines of the notes.
- **WR-198 The graph types.** 2026-12-25: "the graphs in general should have the options of: candlestick (only where it makes sense), bar, area, line".
  2026-12-26: "the stock widgets should only be shown with the candlestick chart, same goes for the exchange rate widget." Meaning: both start with
  candles and the gallery shows them with no other graph; bars, area and line stay settings.
- **WR-199 The weather summary says more.** 2026-12-25: "the weather summary widget got a little bit too simple. add some more information there, you can
  also add weather icons etc."
- **WR-200 The weather group looks like the system widgets.** 2026-12-25, of pictures with a pick marked for each widget: "Build your picks". The picks: weather
  summary, a bar an hour of the temperature, the hours with rain in blue, the sky, the day's high and low and the temperature in the title bar; rain, a bar a quarter of
  an hour, "Stops in 45m"; air quality, one thick bar in the scale's six coloured bands; sun, the gauge filled from sunrise to now; moon, the moons from tonight to the
  next full or new one. Meaning: WR-176..WR-190 hold for all five.
- **WR-201 One look for every single value.** 2026-12-25, the same "Build your picks": the weather's, the air's, the sun's and the moon's single values have the system's card. The
  title bar says the value and the body is the graph of that one value; one without a graph is words; a small card is name, figure and one line.
- **WR-202 The forecast's body is its days alone.** 2026-12-25: "the forecast widget should show the tomorrow stays dry text on the topright and not in
  the body, the body should only contain the individual forecasts for the days." Meaning: the sentence stands at the title bar's end.
- **WR-210 The habit and screen time widgets are styles of one widget each.** 2026-12-25: "we have a widget that can have many layouts, so i want you
  to propose a few different layouts for the same widget / content so that the user can choose what he likes most. (how we do it for the cpu widget for
  example)", then, choosing from the drawings: "Build these layouts. Habit tracker: 1 List, 3 Week, 4 Run, 8 Big checks; Habit history: 1 Squares, 3 A row per
  habit, 5 Dots, 7 Blocks per day; Screen time: 1 7 days, 3 Bar against usual, 4 Gauge against usual, 5 7 days and usual line, 6 30 days, 11 Days split by app;
  Screen time apps: 2 Icons and bars, 3 Columns, 5 Icon, name, time, 8 One split bar, 9 Split gauge, 11 Areas". The first of each is a new card's.
  On seeing them built: "show different screentime apps in different colors. based on their app icon", "dont center habits in the grid if there are only 5 to
  display", "other than that i think they look good".
- **WR-230 The contact has no picture.** 2026-12-25, shown two proposals with the initials in a round picture: "for the contact widget i would like you do
  design one without the initials / profile image". Meaning: the card of one person shows no photo and no initials at any size; the title bar says who they are,
  the ways to reach them fill the body (WR-176..WR-190). My reading, not his words: the Contacts list, another widget, keeps its initials.
- **WR-197 The timers look like the system widgets.** 2026-12-25, the owner's picks from pictures: "Alarm: Week with day names; Countdown: Bar alone;
  Stopwatch: Lap bars, buttons above; Pomodoro: Buttons above the bar; Focus session: Button above the bar". Meaning: WR-176..WR-190 hold for the
  alarm, the countdown, the stopwatch, the pomodoro and the focus session: the title bar says the name and the time, one line with the buttons stands
  over one thick bar that fills the card. The countdown has the bar alone. The alarm's bar is its week, the days named under it; a ringing one's Snooze and Dismiss
  fill the card. The stopwatch's is a column a lap. No lists, tables or facts join in a larger card.
  WR-65..WR-68 (where the buttons and the bar stood on the old cards) are superseded by it; the buttons stay icons at the right (WR-64, WR-71).
- **WR-230 A timer's on and off is in the title bar.** 2026-12-25, the owner: "alarm on / off toggle should go into header", "focus session start / stop
  should go into header as well, on the right side of it". Supersedes WR-197's "Button above the bar" for the focus session.
- **WR-203 The date comes in many styles.** 2026-12-25, the owner: "for date you can be creative and add many more as well", then picked from drawings: "Date details — Words and
  numbers: 1 Big day, 2 Stack, 4 Cropped, 6 One line, 7 Outline, 8 Three columns · Real things: 9 Desk calendar, 10 Tear-off block, 11 Flip board, 12 Wheels, 13 Watch window,
  14 Dot display, 15 Digital, 16 Stamp · Week month year: 17 Week pills, 18 Neighbours, 20 Small month, 23 Year ring, 24 Three rings · Page style: Keep it", and of the first ones
  "Written, as today + Numbers, as today". Meaning: those nineteen beside Written, Page and Numbers. Cropped runs off its card on purpose.
- **WR-220 The weather summary's hours, the air's point, the sources' links.** 2026-12-25: "for the weather summary widget, the temperature graph on the bottom is not really usable, try to
  improve on this widget if not already done so." "air quality should get a gauge layout as well, but it should not be a filled gauge, just a point that moves on it. the segments there should
  always have their color and be highlighted when the point is in the segment. same style should be for the progress bar, also get a point / slider that moves around on it." "when the data
  source is shown like open meteo it should also show a link to it." "the datasoruces for the widgets should be linked on the bottom of the widget settings with an icon as well."
  *(The sources' links: superseded by WR-231.)*
  Meaning: each hour of the summary has its temperature on its bar; the air's place on its scale is a point (over WR-43's fill). Asked where else, he said "Only air quality".
- **WR-231 The data sources are in About.** 2026-12-25: "the sources in the individual widgets should not be shown there anymore, all the sources
  should be listed under an own section in about." Supersedes WR-220's links at the bottom of the widget settings and WR-131's "dont show weather
  source in general settings".
- **WR-232 One click switches.** 2026-12-25: "the toggle button sometimes still bugs so that i have to click it twice or similar. this should not be."
  Meaning: every on/off control changes on every click, also on quick ones.
- **WR-233 A time is never picked from a list.** 2026-12-26, of the week calendar's hours: "for the week view you should be able to select the start
  and stop time of the day, right now it is just a select dropdown, times or ranges like that should never be selectable by just having a full list of
  them. implement a proper time selector there or reuse an existing one". Meaning: a time of the day, a part of the day or a date is picked with the one
  time and date picker, everywhere. My reading, not his words: a few lengths of time ("1 hour, 24 hours, 7 days", "every 5 minutes") are no times of
  the day and stay the slider or the choice they are.
- **WR-16** *(Retired 2026-11-22.)* Atoms on one universal spacing, asked for the now playing group alone ("for now
  just for the now playing group"). The owner reset it: "actually they should not all have a shared base. i think it
  makes more sense for them to keep their individuality. basically reset them to what they were a few days ago";
  asked which point, "before 19th. but the single metric widgets stay". The now playing widgets keep their own layout
  again, judged by WR-1..WR-15. Still in force from that day: "all the now playing widgets should have the option to be
  hidden when noting plays. in edit mode they should appear normally though".
- **WR-234 Live desktop icons are live tiles.** 2026-12-26: "go over all the icons again. they look bad at the moment. dont do the gauge look, the general
  layout is just not good." And: "they dont actually have to look the same way as the other "icons", they should just behave the same way. for
  example you can show a full-icon sparkline chart." Shown three designs: "A, live tiles". Built: [S-24020]..[S-24028].
- **WR-235 The formats are in the widgets, marked as global; three tabs on the General page.** 2026-12-26: "the format settings, move them into the
  individual widgets that use the setting and mark them as global, like the refresh settings"; "in general the language should be the first setting";
  "data should be moved into the general tab again"; "data sources should be behind an expand panel, move the versions over to about as well, hide
  them behind an expand panel as well." Built: [S-24370]..[S-24375]. This changes WR-131's open sections (its version notes are on the website since 2026-12-29, [S-24768]), and WR-231's place in About.
- **WR-236 System widgets: one refresh interval, time spans, added metrics, each processor's history.** 2026-12-31, after asking what the old
  Themia's system graphs had that this one has not: "add a global refresh interval to the widget settings that sets the refresh interval for all
  system widgets", "add graph span selector back as well", "add a metric picker which adds the metrics to the widget again", "read openhardwaremonitor
  again", "add amber battery step", "bring back the IOPS, the per core history as well". Built: [S-24830]..[S-24835].
  This changes WR-180, WR-181 and WR-187 for the metrics the user adds to a card, and for those alone.
- **WR-237 The settings rows pick directly; the bar stands out; light cards are bright.** 2026-12-31: "you should be able to set the header text for
  the widgets under content", "style card or transparent should be a selector like the Mode selector under appearance", "same goes for graph
  type", "same goes for title bar", "the card color selector should be the same component as the accent color selector under appearance",
  "background image should be selectable directly without having the expand panel", "removing and replacing the image should also not be in the
  expand panel but directly in the row", "you should be able to make the background image of a widget less visible, e.g. more transparent or
  opaque", "the top edit bar and the menus that also expand from it should get an outline in the primary color so that they are more
  distinguishable when shown"; then "font should be a setting in the appearance page, not in the more page only.", "in themia default light mode
  the fences and widgets are not that bright, it seems like they are partially transparent. they definitely dont have the same lightness as the
  topbar and menus. fix that", "generally all the color pickers should be made like the accent color picker", "the icon picker should also have
  the same preview of a few icons as the color picker has with the colors" and "when i select an icon in the icon picker the whole list
  refreshes. fix that"; "the colors that are shown in the selectors should be the colors that
  other widgets already have set for that are set for other properties (after the ones that are set for that specific property)". Built:
  [S-24836]..[S-24839], [S-24841]..[S-24844], [S-24846]..[S-24848].
- **WR-238 Two or three fixed options are picked in the row.** 2026-12-31: "when a select box only has two or three options (hardcoded ones) it
  should be an inline selector and not an expand section. fix this everywhere. properly add text or icons to the select options where
  applicable." Built: [S-24881].
- **WR-239 A picked card colour is drawn as picked, its text follows.** 2026-12-31: "when i change the card color to black in light mode it still almost shows white. why? fix that. but fix it
  wholistically, not just a stick to fix it. proper correction at the root of the problem." … "when a card color is set the background image is ignored. then there should also not be a
  background setting if it is ignored anyways". Built: [S-24885], [S-24886].
- **WR-240 The bars melt into the screen's edge; a lasso hides the bar.** 2026-12-31: "the topbar and also the screenswitcher as well they should connect to the screen edge, similar to how
  widgets melt together they should melt together with the screen edge and have a radius as well with which they melt together" … "when i start to drag and create a lasso on the desktop the topbar
  should hide during the process, same way as it does when i drag something". Built: [S-24882], [S-24884].
- **WR-241 The Apps widget.** 2026-12-31: "implement and add the apps widget again where you can see all the windows apps." Built: Folder's SPEC [S-24891], [S-24892].
- **WR-242 System widgets: no graph, the metrics' order, the title bar's metrics, the reading as one.** 2026-12-31: "for the system widgets with the new metrics there should also be a no
  graph style. you should be able to rearrange the metrics" (then: "i mean reorder the metrics"); "you should be able to choose which metrics to show in the header of the given system widget"; "the cpu
  utilization of the 49% memory used stuff should also be a metric that can be shown. smae for up and download etc." Built: [S-24887]..[S-24890].
- **WR-243 A processor's graph never moves.** 2026-12-31: "when showing multiple cpu graphs they shift their layout with their values. this should not happen. everyone should have a
  fied position and size and not shift based on value". Built: [S-24895].
- **WR-244 The weather summary is the weather now, in a layout of its own.** 2027-01-01: "the weather summary should not show the graph anymore. it should just be a summary of the
  current weather condition. bigger icon, not the standard header, the weather summary widget can have its own layout and style in that regard". Supersedes WR-199, WR-220 and
  WR-200 for this widget. Built: its SPEC [S-24910]..[S-24914].
- **WR-245 The title bar's metrics: the value alone, by commas.** 2027-01-01: "the metrics that are shown in the system widgets header should actually not have a description of the metric, just
  the metric itself and also a tooltip when you hover. the up/down metrics dont have to have the constant width space, layout shifts when values change are ok." and "the metrics should be split by comma
  in the header". Supersedes WR-189 for the title bar. Built: [S-24904]..[S-24907].
- **WR-246 Every widget has colours of its own.** 2027-01-01: "let me customize the colors of every individual widget as well. for example the color of the bar chart, or even
  the colors of the segments. it should be customizable on a widget level." A widget that draws a part in a colour that says something lists it ([S-24915]); one of text
  and icons, or of colours that are data, has none. Built: [S-24915]..[S-24921].
- **WR-247 A level never changes a widget's background or its layout.** 2027-01-02: "for the system widgets when they are in a section like the orange one for example their background
  changes. this should not be. also there is a layout shift as well because then it is shown as card. this should not be. keep it subtile. dont change the background completely or
  at all actually. fix that for all of them". Meaning: caution and critical colour the value and its graph, in every widget, on Card and on Transparent. Built: [S-25145]..[S-25147].
- **WR-249 The weather summary has an alignment, its icon follows.** 2027-01-02: "for the weather widget you should also be able to choose alignment" and "you should move the icon and text when the
  alignment is changed in the weather summary widget. for example when right aligned so that the icon is right most." Built: its SPEC [S-25150]..[S-25153].
- **WR-248 Background is a matter of style.** 2027-01-02: "background card or transparent should actually go into style for all the widgets, then you can also properly hide or
  show the colors if they can get edited or not." Meaning: Card or Transparent is the first row of the Appearance tab, and every colour under it is there only while it
  colours something. Supersedes the place WR-127 and WR-140 gave it. Built: [S-25135]..[S-25137].

## Content

- **WR-10 Defaults, never hidden.** 2026-11-19: "even if there is no rain in the next two hours or even if there is no
  cpu data available it should show the default values in the graph and not just not show the graph. for both cases.
  also for other widgets." No data, no account, not set up, offline: the widget keeps its face (its graph, its rows,
  its month, its reading as "--") and says why in a compact line; it never swaps its face for a status line alone.
  2026-11-23, of the device widgets' items: "if elements are not shown like the battery percentage for example, it should
  also not show them in the design, not just grey them out." A device item's part the device has none of (a battery
  percentage, its bar) is not drawn and takes no room; the item keeps its icon, its name and its details saying why.
- **WR-11 One base, little variance.** 2026-11-19: "they dont need to have an icon neccsarily, but they should reuse
  the same base. generally i feel like the widgets have to much variance in themselves. they should reuse more of the
  same components." Rows look like rows everywhere (same heights, type, padding, hover band); facts lists, item lists
  and section headings are the shared components.
- **WR-12 Nothing changes size on hover or press.** 2026-11-19: "some widgets like the now playing scrubber changes
  text sizes when hovering over it with the mouse" … "this should not be". Text, items and the scale of a block are
  the same at rest, under the pointer and pressed. 2026-11-19: "there are layout shifts when i click add task in the
  task widget. layout shifts for these kind of inputs should never happen. fix for all the widgets". An inline input
  stands in exactly the box of what it replaces: opening, typing, committing or cancelling it moves nothing else.
- **WR-13 Hover lights the item under the pointer, edge to edge.** 2026-11-19: "the hover areas of the disk widgets
  are fucked up and wrong. when hovering over a widget it also does not show the hover effect, it just shows it for
  all the other same kind disk widgets."; 2026-11-19: "when hovering over an email it highlights multiple emails. it
  should only highglight exactly the same item, not all from the sender for example as it does right now." Hover
  lights exactly the item under the pointer; a link to another widget lights only that same item there, never
  several items that share a sender, organiser or kind. Only an item a click acts on lights at all (WR-92).

## Exemptions granted by the owner

- **Pictures and video.** A kind whose face is a picture or a video filling the card edge to edge (gallery, video,
  cover art) meets WR-1..WR-4 by that picture.
- **A small gauge drops its name line.** 2026-12-16, asked "On a small gauge, may the name line go once it is too small
  to read?": "Yes, drop the name". The gauge's name line is not drawn under 9 DIP and the value stands alone centred in
  the ring (WR-99); nothing else of WR-18 is relaxed.
- **Tiles stand centred.** 2026-11-19, asked whether a quick toggle's or power button's icon and name may stay
  centred in the tile: "Centred is fine". The bands over and under a tile's face are alike; nothing else of WR-1..WR-4
  is relaxed.
- **A one-line face may stand centred.** 2026-11-19, asked about clock, date and the Header widget, whose one line grows
  until the width stops it: "Centred is fine". The leftover height is shared alike over and under the line.
- **A reading that fills one side may stand centred on the other.** 2026-11-20, asked whether a reading and its caption
  that fill the card's height but not its width (or the reverse) may stand centred like the clock, or the widget should
  rearrange to fill (the caption beside the reading): "Centred is fine". The block grows until one axis stops it, and
  WR-1..WR-4 hold on that axis; the leftover on the other axis is shared alike on both sides. Lists, graphs and items
  are not relaxed.
- **A wrapped grid keeps fixed cells, a gap at the right.** 2026-11-23, asked "When the weather forecast's Grid style or
  the calendar's year view wraps onto a second line, how should the day/month cells behave?", the owner chose "Fixed size,
  gap at right": "Every cell keeps its own size (80 DIP) at every card width; whole columns only, so up to one cell of
  empty room stays at the right edge. Matches 'one fixed size'." In such a grid the room past the last whole column,
  less than one cell, is not a WR-3 or WR-5 failure; only the last line is cut, by the foot (WR-4).
  The same day, asked of the item base's Grid arrangement ("Item grids: keep fixed cells with room at the right, like the
  forecast grid?"), the owner answered "Fixed, gap at right": every widget on the item base in its Grid (the device lists,
  Bluetooth, device batteries, meetings, notifications, email, contacts) keeps fixed cells with that room at the right.
- **The Metric widget's head: name top left, value top right.** 2026-11-23: "the metric should have the name and an icon for
  the metric on the topleft and then the current value of the metric on the topright".
- **The Metric widget's value face: title left, value right.** 2026-11-23: "when only the metric value is shown it should
  show the title one the left and metric on the right. left and right aligned respectively." In the value style the title
  stands at the left inset and the value at the right inset on one line, centred down the card; the room between them on
  a wide card and the bands over and under the line on a tall one are not WR-1, WR-3 or WR-4 failures.
  **Changed 2026-12-08:** the Metric widget is gone ("the metric concept i want gone. this should be put into individual
  widgets again."), so this entry and the one over it have no widget left to apply to; name at the left and value at the
  right is the item's own anatomy now (WR-21).
- **Quick toggles go under the least widget.** 2026-11-23, of the quick settings, whose least then stood at the 32 of WR-14:
  "the toggle buttons should be possible to be even smaller". A quick setting's (and a power button's) tile goes down to its
  glyph at 12 in a 4 inset (20); its words keep the 9 floor of WR-14 and give way before the glyph.
- **A device list's block gap.** 2026-11-23, of the device widgets: "optionally it should be possible to add a block gap
  into the widget so that they are dymanic but it looks like different widgets"; and the same day: "gap between items should
  be settable as blocks, from 0 to x blocks." With a device list's "Gap between items" at 1 to 4 blocks (none by default),
  that many grid cells stand between two items and the card paints a ground under each item alone, so each
  looks like a widget of its own; that room is not a WR-2 or WR-5 failure. Every item keeps WR-1, WR-3, WR-4 and WR-6.
- **Device items: the bar under the icon.** 2026-12-08: "the device and bluetooth widgets etc should be left alone more or
  less. i like them how they are, you can orient yourself on those. put the progress bar from the right side underneath the
  icon though." Asked "Device widgets: where should the progress bar go now that it leaves the right side?", the owner chose
  "A: under icon only": "Short bar, as wide as the icon, directly beneath it. Name, details and the big percentage stay
  untouched." A device item's bar is that short bar under its icon, the two centred down the item; the bar no longer
  stands at the item's right side (from 2026-11-23, "it should be all the way on the right side as a vertical bar and not
  horizontal anymore", replaced).
- **Single readings: the device item.** 2026-12-08: asked "Single readings (Memory, Ping, Disk, Stock, Exchange rate, Air
  quality, Weather now, Moon, Recycle Bin): which one look should all of them share?", the owner chose "A: device item":
  "Same anatomy as the device widgets: icon, name + detail line, big value right, bar under icon where there is a share.
  Fixed sizes, no giant icons." His sample: "Memory / 16.6 of 32 GB". A single reading's default style is that item: its
  kind's glyph, the kind's own name as the title over one detail line, the value at 28 at the end, the bar under the
  glyph for a share (CPU, GPU, Memory); the network's download and upload are two such items. The title naming its own
  kind is not read against "no context in a widget" ([S-12801]), and its fixed size (one item tall, no reading scaled up
  to fill the card) is not read against WR-7 or WR-14.
  **Changed 2026-12-08, of the renders:** "the progress bar of the general widgets should be moved again, it should be
  moved underneath the metric the same way it is underneath the icon, but the metric text can also be made a little smaller
  so that the progress bar fits properly." The bar stands under the value at the item's end, as wide as the value, where
  it stood under the glyph; the value is set a little smaller for it. And: "i like the design of the memory cpu gpu etc
  widgets, but i want a graph there as well. one design should be the graph behind the widget and one design should be the
  graph underneath."; "same graph design should be done for the stocks and exchange rates widget. the stock and exchange
  rate widget should be unified into one, and the stock chart and rate history should be removed (as they are integrated
  into the stocks widget now)". And of the Metric widget (one widget, its metric picked): "the metric concept i want gone.
  this should be put into individual widgets again."
  **Changed again 2026-12-08, asked:** "Bar under the value: also on the device widgets you liked (Bluetooth, battery,
  drives, USB sticks), or only on the readings (CPU, Memory, GPU)?": "all items, but i want the bar on the right side
  actually vertically." The bar is a vertical bar at the item's right side, on every item. Asked where an item's unit goes
  so the numbers right-align (WR-21), he chose "Under the number": "Number right-aligned at the edge. Under it, small: the
  unit (MB/s, ms, USD)."
  **Changed 2026-12-09, of the audit sheets (bases 1 and 2):** "i would like to try a different layout of the base 1 and 2
  design with the progress bar again: 16 MB/s <- this text should be centered above the progress bar / progress bar here ,
  should have a fixed width / the whole block is then right aligned as it is now as well. possibly have it be squared (the
  block)"; "one line but with the progress bar should basically have the width of the height, therfore square"; "and when
  no bar is shown it should just align to the right. additionally the unit should be shown in the same font size as the
  value itself." The value and its unit are one line, the unit at the value's size; the bar lies under that line, as wide
  as the block is tall, the line centred over it and the block at the item's right; an item without a bar ends its line at
  the right. The vertical bar and the unit under the number are replaced.
- **List widgets: one row, two densities.** 2026-12-08: asked "List widgets (Mail, Feed, Recent files, Clipboard, Tasks,
  Folder, Notifications, Contacts): which row should they share?", the owner chose "Both, as a density": "One row component
  with two densities: Regular (two lines, big lead, exactly the device item) and Compact (one line, small lead). Each list
  picks a sensible default; user can switch."
  **Changed 2026-12-08, of the renders:** "the feed widget is too spacious, i want you to create a dense version for it
  that you can also use for other widgets"; "the notifications are too spacious, try to use the same dense design as the
  rss feed there as well"; "mail is too spacious as well"; "contacts are too spacious". The lists' two-line row is a dense
  one, shared by them; the item-sized row is not their default.
- **Calendars by timespan; no week planner.** 2026-12-08: "the calendar should also have a style where it shows the events
  for every day"; "there should be different calendar widgets for the different timespans, one should be for the day, week,
  month, and also for the year."; "the week planner should be removed".
- **System: no cores or engines widget; adapters as the device list.** 2026-12-08: "cpu cores view and gpu engines should
  also go away."; "network adaptors should have the same design as the usb sticks for example."
- **One of a list is a widget too; a device list's items are chosen.** 2026-12-08: "an individual contact should be
  placable as a widget as well. the widgets like network drives or usb sticks i should be able to select the ones shown".
  A list of people or devices has its single-item widget beside it in the gallery (a contact, a drive, a Bluetooth
  device), and every device list's settings let the user tick which of its devices show.
- **The gallery shows no desktop grid.** 2026-12-08: "for the gallery preview you should not actually show the desktop grid
  inside the gallery preview."
- **A stock shows its company's logo.** 2026-12-08: "for the stock like msft you should try to show the image of the
  company / logo if this is available via the api that we use." Where the quotes' own source gives a logo it leads the
  stock's item; without one, the glyph.
- **The stock's graph says its prices and times.** 2026-12-26: "for graphs it is hard to understand their values, right now they are basically
  all just sparklines, for the stock graphs try to add pricing information into the graph as well and also time information. just for the stock
  graph for now." The stock widget alone (a stock, a coin, an exchange rate) writes round prices beside its graph and times under it, with its title bar and without; for it
  WR-187's "only the graph", WR-191's "nothing is written on them" and the "sparkline" rules before them do not hold. Every other graph stays as they say.
- **The graph behind runs behind the item's text.** 2026-12-09, asked of the graph behind an item (the audit read its
  line under the title and the value against WR-20) "Graph behind: may the line run under the item's text?": "Yes, keep
  it". A graph behind an item is drawn behind its words and numbers and is not read against WR-20; a mark in front (a
  dot, a badge, a bar, the status glyph) still is.
- **No backwards compatibility.** 2026-12-08, of the kinds this redesign removes or reshapes: "you dont have to keep
  backwards compatibility."
- **Now playing's transport stands right-aligned.** 2026-11-23: "for the now playing widget move the action buttons on
  the right side of the text and right align them". The previous, play/pause and next buttons stand at the right inset,
  beside the texts or alone; the room at their left when they stand alone is not a WR-3 failure.
- **Quick settings and power buttons: one size and place of words.** 2026-11-23: "at the same size the text and icon size
  for the toggle widgets and power widgets should be the same regardless of the amount of text." and "they should also be
  at the same location, the text should not wrap". A Tile's or Round's glyph and name are planned in one box as wide as the
  family's widest name on one line, centred in the card; the room either side of a shorter name is not a WR-3 failure, and
  its glyph's shape may set its ink a few DIPs off centre across. Down, the face stays centred on its ink.
- **Desktop icons keep Windows' look.** 2026-11-19, asked whether the widget rules apply to desktop icons: "Keep
  Windows' look". A desktop icon follows Windows' icon cell (and the icon layouts, [S-13970]), not WR-1..WR-6.

Nothing else is exempt. Graphs are not: 2026-11-19, asked whether a graph's plot should reach the card's edges: "Plot
edge to edge" (the plot and its fill reach the card's edges, the labels stand inside it, over the plot).
