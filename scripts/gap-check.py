"""[S-12815] [S-12831] The gap check: every widget kind, in every state its renders offer, at the size matrix (21 boxes from
20 x 20 to 800 x 800, [S-20606]) and at its range, measured for the empty band between its ink and its card's edges, against
the owner's rules as worded in docs/WIDGET-RULES.md. The inset is the side's own ([S-20603], scripts/sizing.py): 12 from 54 DIP
up, 5 at 30, 2 at 20. Needs a Debug build of the app.

usage: python scripts/gap-check.py [--exe <Themia.exe>] [--out <dir>] [--kinds a,b] [--jobs 4] [--timeout 120]
       python scripts/gap-check.py --self-test   # the judge's rules on made-up cards, no render

For each kind (`--changed`, the default, `--kinds` or `--all`) it draws each state the build's catalog lists, and
[S-14814] each other style it lists in its first state, once a build for every check (scripts/renders.py, [S-14341]
[S-14342]),
with `--render widget <kind> <png> --state <s> --sizes matrix --transparent --layout-json <json>` and again at `range`, crops every card at the box the render laid it in (the layout's x, y, w, h: [S-14300]), finds its first and
last row and column of ink (a pixel off the card's own colour), and judges:

- WR-1 top: the band over the first ink is at most the inset (the padding inside an item, WR-3) and the 4 DIP the
  measure may be off by (antialiasing, a glyph's own room in its box). Where the card's items stand on its top edge
  (the layout's item boxes, `ItemMark`), the band over the ink is the item's own padding and the item check
  (scripts/item-check.py) judges the boxes instead.
- WR-4 / WR-7 foot: the band under the last ink is at most the inset and the 4 DIP, but in a card with items: the room
  under the last item is theirs (the last cut by the foot, or empty under a short list: WR-4, WR-5, [S-14810]), judged by
  the item check.
- sides: the band beside the ink, either side, is at most the inset and the 4 DIP. Where the card's item boxes reach
  both its edges (a list's rows), the band beside the ink is the items' own padding and a short title's room, and the
  item check judges the boxes instead (WR-3: "An item's box (its row band, cell, hover area) runs from the card's left
  edge to its right edge"), as for the foot; the ink rule stays for a card without items and one whose items do not
  reach both edges (owner, 2026-11-20, of this check flagging list rows whose short titles leave the right band wide:
  "you should choose what works").
- [S-6754] a graph's plot (the chart's box, `plots` in the layout) of a card that is no list runs edge to edge at the card's foot
  (the design's D6): from the left edge or from the end of the reading beside it to the right edge and the foot, or to its own labels
  under it; one that touches no edge stands on the card's inset (bars of days or hours). A kind named a graph and drawn with no
  plot is a finding (WR-10) from its natural size up; a smaller card may show its reading alone ([S-20602]).
- [S-14303] a free field (`fields` in the layout: the note's editor, the scratchpad's pad) holds what its person put in
  it where they put it: it runs from the card's left edge to its right (a field short of either is a finding) and is the
  card's sides; where it reaches the card's foot it is the foot, and where it starts on the card's top the top, so the
  text or strokes in it are not judged by their bands there; what stands over or under it (a tool line, a pad's
  toolbar) is judged by its ink as any card's.
- [S-14810] columns side by side from the card's left edge, each from its top edge to its foot (a forecast's days):
  the room past the last is theirs (WR-4, WR-5: fewer items than room leave it empty), as the foot is a list's, and the
  item check judges them; their left band is judged by the ink as any card's.
- [S-14302] a mark over the content (`marks`: the sources' problem glyph, KitStatus, over the content's top end) is no
  ink of the content's: it is left out of the measure.
- [S-14319] a held reading (`holds`: a running time held to its format's widest form, owner 2026-11-20: "the clock
  right now changes its layout depending on the time that it shows because not all of the chars have the same width")
  is judged across by its template's ink, the box every value it shows stands in: a "1:11" padded where "88:88" stands
  reaches the sides by that box, never by the narrower ink it shows now; [S-15675] and down by its template's ink where
  the dump measured it (`ink`): a "42" flat on the baseline stands where the template's round "88" dips under it.
- [S-14304] a text cut with its ellipsis at the width it was given (`cuts`) ends where its last whole letter and the
  ellipsis fit: where it ends the card's ink, the room after it is the cut's (less than the next letter), not a band, and
  the end side is read as on the inset.
- [S-20604] a card that is no list (no items but its title bar or the one that is the card: WR-171 took the item bases and their
  rules away) starts its content from the inset at the top left, the room under and beside it empty, or stands it in the
  middle, one object alone (D6); where its person set an alignment it stands there. How much room is left is the size check's list.
- [S-14312] a lower bound: no text's ink stands inside the inset. Each text the layout names (`ink` and `texts`: every
  TextBlock, outside items and in them) is measured on the PNG within its own box (its ink against the box's own ground),
  and ink closer to a card edge than the design lets a box of this size have it (`sizing.least_inset`, the size check's rule) is a
  finding ("text in the inset"); a text in a plot or
  a free field, and a picture's or a desktop icon's card, are not judged (the plot, the field, the picture own the edge),
  nor a text in an item against a card edge the item's own box is (its padding stands there in the inset's place, WR-3:
  the item check judges the box), nor [S-14314] a text in a column's head (`heads`: the month's weekday letters, whose
  box is their column's across) against a card edge the head's box is. A text whose box reaches the edge but whose ink
  does not is fine.

The exemptions the owner granted (docs/WIDGET-RULES.md "Exemptions"): a kind whose face is a picture or a video
filling the card edge to edge meets WR-1..WR-4 by that picture: [S-16514] [S-18720] a face whose layout names a picture
(`pictures`: the picture base's, now playing's cover alone, its Full art) reaching every edge of its card, with the picture
base's item under it counted in (`pictureBase`'s foot), by the face, never by a kind's name; a desktop icon keeps
Windows' icon cell (not judged); a tile's face (quick toggles, power buttons) is planned in one box whatever its name says
([S-17153]) and judged down alone: the bands over and under it alike. A reading stands centred ([S-14301], owner
2026-11-20: "Centred is fine"): the two bands of an axis alike, not within the inset. Across it stands where its card's
alignment puts it (the layout's `align`, [S-6583]: a kind that aligns in its style draws
the alignment shown, any other is centred): centred, its two side bands alike; at the start, its left band within the
inset and its right free; at the end, mirrored. Down it is always centred. [S-16517] Now playing's transport alone (every
ink inside its buttons) stands at the end whatever the alignment (owner, 2026-11-23: "right align them"). Every render runs
under a hard timeout and is killed when it overruns. Writes <out>/gaps.md (the whole matrix), <out>/gaps.json and
<out>/findings.txt; exits 1 on any finding.
"""
import argparse
import json
import os
import re
import sys

import numpy as np
from PIL import Image

import ink
import messages
import renders
import sizing

TOLERANCE = 4.0  # DIP the ink measure may be off by
SIZES = ['matrix', 'range']

# docs/WIDGET-RULES.md, "Exemptions granted by the owner": a picture or a video filling the card edge to edge. [S-16514]
# [S-18720] A face says so in its layout (`pictures`: the picture base's picture, now playing's cover alone, its Full art)
# and is exempt where its picture reaches the card's edges: by its face, never by its kind's name (no list of kinds).

# docs/WIDGET-RULES.md, "Exemptions granted by the owner" (2026-11-19): desktop icons keep Windows' icon cell.
WINDOWS_LOOK = {'desktopItem': "a desktop icon is drawn as Windows' own: icon and name in its cell"}

# docs/WIDGET-RULES.md, "Exemptions granted by the owner" (2026-11-19): a tile's face stands centred.
TILE = re.compile(r'Toggle$')
POWER = {'power'}

# docs/WIDGET-RULES.md, "Exemptions granted by the owner" (2026-11-23): Now playing's transport stands right-aligned ("move
# the action buttons on the right side of the text and right align them"), alone too. [S-16517]
TRANSPORT_RIGHT = {'music'}

# WR-192 (owner, 2026-12-25: "make them into different layouts then: 1, 2, 4, 5"): the quick setting's Light bar has its lamp
# along the card's foot, icon and name in the middle of the room over it. The lamp has to reach the foot's inset. [S-22804]
LAMP_AT_FOOT = {('quickToggle', 'bar')}

# WR-210 (owner, 2026-12-25: "7 Blocks per day"): a day's blocks stand on the card's foot, the room over them is what was not
# done. They have to reach the foot's inset. [S-21174]
FROM_FOOT = LAMP_AT_FOOT | {('habitHistory', 'blocks')}

# [S-6754] The graph kinds: drawn on the one chart, their plot edge to edge in every state.
GRAPH = re.compile(r'(History|Graph)$')
GRAPHS = set()
# A kind whose name reads as a graph's but whose face is items, judged as any card's: the habit history is a grid of
# squares of one fixed size ([S-21171]), never a plot.
NOT_GRAPHS = {'habitHistory'}
EDGE = 0.5  # DIP: layout rounding
PROBLEM = 'E7BA'  # the warning triangle
LINE = 60  # DIP: the one-line card, whose content a larger one keeps in its top as it stands there
SMALL_FACE = 100  # DIP: under this wide a lone button stands in the middle


def classify(kind, style=''):
    """[S-14305] The one place a kind's class is read, from its name (and its style): 'windows' (the owner's exemption, not judged; a picture's is read from the face, `picture_box`), 'tile' (centred, judged
    down alone), 'graph' (its plot edge to edge) or 'card' (any other). A catalog of the kinds' traits can stand in
    for it here alone."""
    if kind in WINDOWS_LOOK:
        return 'windows'
    if TILE.search(kind) or kind in POWER:
        return 'tile'
    if (GRAPH.search(kind) and kind not in NOT_GRAPHS) or kind in GRAPHS:
        return 'graph'
    return 'card'


def graph(kind, style=''):
    return classify(kind, style) == 'graph'


def plot_box(layout):
    """The plots' union in the card (DIPs), or None without a plot."""
    plots = (layout or {}).get('plots', [])
    if not plots:
        return None
    return (min(p['x'] for p in plots), min(p['y'] for p in plots),
            max(p['x'] + p['w'] for p in plots), max(p['y'] + p['h'] for p in plots))


def picture_box(layout):
    """[S-16514] The pictures' union in the card (DIPs), or None without one; [S-18720] with a picture base's foot item room
    (its item under the picture or over its foot), the base's own face."""
    pictures = (layout or {}).get('pictures', [])
    if not pictures:
        return None
    pictures = pictures + [b['foot'] for b in (layout or {}).get('pictureBase', []) or [] if b.get('foot')]
    if not pictures:
        return None
    return (min(p['x'] for p in pictures), min(p['y'] for p in pictures),
            max(p['x'] + p['w'] for p in pictures), max(p['y'] + p['h'] for p in pictures))


def edge_to_edge(box, layout):
    """Whether a box reaches every edge of its card."""
    if box is None or layout is None:
        return False
    l, t, r, b = box
    return l <= EDGE and t <= EDGE and r >= layout['w'] - EDGE and b >= layout['h'] - EDGE


def field_box(layout):
    """[S-14303] The free fields' union in the card (DIPs), or None without one."""
    fields = (layout or {}).get('fields', [])
    if not fields:
        return None
    return (min(f['x'] for f in fields), min(f['y'] for f in fields),
            max(f['x'] + f['w'] for f in fields), max(f['y'] + f['h'] for f in fields))


def measure(path, page):
    """[S-14300] Each card's bands, measured inside the card's own box as the render laid it (the layout's x, y, w, h in
    the page's DIPs): never a card found by its alpha, which took a size label over a card for its top rows and skipped a
    small card, pairing every later card with the wrong layout. [S-14302] Its marks
    (the problem glyph over the content's top end) left out."""
    im = np.asarray(Image.open(path).convert('RGBA'))
    scale = sizing.raster(im.shape[1], page)
    out = []
    for card in page['cards']:
        w, h = card['w'], card['h']
        # The card's own rim (its outline and its rounded corners) is not ink.
        mask = ink.ink_of(ink.crop(im, card, scale), scale, 30)
        # [S-14302] A mark over the content (the problem glyph) is not the content's ink.
        for m in card.get('marks', []):
            y1, x1 = int(np.ceil((m['y'] + m['h']) * scale)), int(np.ceil((m['x'] + m['w']) * scale))
            mask[max(0, int(m['y'] * scale)):max(0, y1), max(0, int(m['x'] * scale)):max(0, x1)] = False
        bands_seen = ink.bands_of(mask, scale)
        if bands_seen is None:
            out.append((w, h, None, None, None, None))
            continue
        left, top, right, foot = bands_seen
        out.append((w, h) + held(w, h, top, foot, left, right, card.get('holds', []) or []))
    return out


def held(w, h, top, foot, left, right, holds):
    """[S-14319] A held reading's sides are its template's ink: the box every value it shows stands in. [S-15675] And its
    top and foot where the dump measured its template's ink down (`ink`): a running reading never moves (WR-15, owner
    2026-11-20: "the clock right now changes its layout depending on the time that it shows"), so it stands by its template
    down as across, and the figures it shows now sit inside that place (a "42" flat on the baseline where the template's
    round "88" dips under it: 4.6 DIP at 520 x 600, which the measure of the drawn ink read as a face off centre)."""
    for k in holds:
        left, right = min(left, max(0.0, k['x'])), min(right, max(0.0, w - k['x'] - k['w']))
        if 'ink' in k:
            ink = k['ink']
            top, foot = min(top, max(0.0, ink['y'])), min(foot, max(0.0, h - ink['y'] - ink['h']))
    return top, foot, left, right


def judge(kind, card, layout, style='', natural=None):
    """The findings of one card; `natural`: the kind's natural size, from which up a graph shows its plot and a reading
    reaches the inset on one axis (None: judged as such a card)."""
    w, h, top, foot, left, right = with_rings(card, layout)
    # [S-18675] The message base in place of the face: judged by its own rules (inset from every edge, centred, its action
    # whole), never as the face's top and foot.
    if (layout or {}).get('messages'):
        return messages.judge(dict(layout, w=w, h=h))
    if top is None:
        return ['WR-10 nothing drawn']
    kind_class = classify(kind, style)
    if kind_class == 'windows':
        return []
    # [S-14305] A tile kind in a style of the item bases (the power button's Thin row, the quick setting's Switch: the card
    # paints an item) is a card of items as any other kind's. The face says it, not the kind's name.
    if kind_class == 'tile' and (layout or {}).get('items'):
        kind_class = 'card'
    grown = natural is None or w >= natural[0] - EDGE and h >= natural[1] - EDGE
    # [S-16514] A picture the face draws from the card's edges to its edges (a cover alone, Full art's band): the face is
    # that picture, which meets WR-1..WR-4 by itself (the owner's exemption for a picture filling the card).
    if edge_to_edge(picture_box(layout), layout):
        return []
    found = []
    limit, deep = sizing.inset_at(w) + TOLERANCE, sizing.inset_at(h) + TOLERANCE
    # [S-14304] A text cut to the width it was given that ends the content's ink: the room after it is the cut's.
    cw = (layout or {}).get('w', w)
    if any(c['x'] + c['w'] >= cw - right - TOLERANCE for c in (layout or {}).get('cuts', [])):
        # Read as no more than the start's band, or the inset: a centred cut line leaves its room alike either side.
        right = min(right, max(sizing.inset_at(w), left))
    if field_box(layout) is None and not listed(layout):
        if graph(kind, style) and plot_box(layout) is None and grown:
            found.append('WR-10 no plot')
        return found + plotted(layout, w, h) + placed(kind, layout, (top, foot, left, right), w, h, plot_box(layout) is not None, style)
    if kind_class == 'tile':
        # Centred, as the owner granted: the bands over and under the face alike.
        if abs(top - foot) > TOLERANCE:
            found.append(f'centred face off centre {top:.1f}/{foot:.1f}')
        # [S-17153] A quick setting's and a power button's face is planned in one box whatever its name says (owner,
        # 2026-11-23: "at the same size the text and icon size for the toggle widgets and power widgets should be the same
        # regardless of the amount of text"; "they should also be at the same location, the text should not wrap"): the
        # room either side of a short name is that box's, and its glyph's own shape sets its ink across. Judged down only.
        return found
    items = (layout or {}).get('items', [])
    on_top = any(i['y'] <= 0.5 for i in items)
    # [S-6754] A graph's plot reaches every edge of its card; where it does, it is the card's top and foot.
    plot = plot_box(layout)
    plot_top = plot_foot = False
    if layout is not None and graph(kind, style) and plot is None and grown:
        found.append('WR-10 no plot')
    plot_sides = False
    if plot is not None:
        l, t, r, b = plot
        cw, ch = layout['w'], layout['h']
        top_edge = layout.get('setup', 0) + EDGE
        # [S-17601] A graph under its items (owner, 2026-12-08: "one design should be the graph behind the widget and one
        # design should be the graph underneath"): the items stand on the card's top edge and the plot starts on the foot
        # of the last of them, running to the card's foot and both edges.
        under_items = on_top and any(abs(i['y'] + i['h'] - t) <= EDGE for i in items)
        # A low card's reading stands beside its plot: the plot starts where the reading's box ends.
        beside = any(i['x'] <= EDGE and abs(i['x'] + i['w'] - l) <= EDGE for i in items)
        if (l > EDGE and not beside) or r < cw - EDGE or (t > top_edge and not under_items) or b < ch - EDGE:
            found.append(f'plot not edge to edge {l:.1f}..{r:.1f} x {t:.1f}..{b:.1f} of {cw:.0f}x{ch:.0f}')
        plot_top, plot_foot = t <= top_edge, b >= ch - EDGE
        # [S-6754] A plot from the card's left edge to its right is the card's sides, as it is its top and foot (WR-3).
        plot_sides = (l <= EDGE or beside) and r >= cw - EDGE
    # [S-14303] A free field (an editor, a drawing pad) is the card's content: what stands in it is its person's, where
    # they put it. Where the field reaches the card's sides and foot it is them (and its top where it starts there).
    field = field_box(layout)
    field_top = field_sides = field_foot = False
    if field is not None:
        l, t, r, b = field
        cw, ch = layout['w'], layout['h']
        field_sides = l <= EDGE and r >= cw - EDGE
        field_foot = b >= ch - EDGE
        field_top = t <= layout.get('setup', 0) + EDGE
        if not field_sides:
            found.append(f'field not edge to edge {l:.1f}..{r:.1f} x {t:.1f}..{b:.1f} of {cw:.0f}x{ch:.0f}')
    # [S-14301] [S-20604] A reading (no item, or the one that is the card; no plot) stands in the middle of its card (owner,
    # 2026-11-20: "Centred is fine"): an axis's bands alike, not within the inset; across, where its card's alignment puts
    # it. From its natural size up it reaches the inset on one axis.
    if (not items or sizing.lone(layout) is not None) and plot is None and field is None:
        if items and natural is not None and abs(w - natural[0]) <= EDGE and abs(h - natural[1]) <= EDGE:
            return found  # The natural card is the base's own design, its item's padding and glyphs as drawn.
        tall = top <= deep and foot <= deep
        wide = left <= limit and right <= limit
        align = 'right' if transport_alone(kind, layout) else (layout or {}).get('align', 'center')
        if not wide:
            found += across(left, right, align, limit, w)
        if not tall and not alike(top, foot, h):
            found.append(f'reading off centre top/foot {top:.1f}/{foot:.1f}')
        if grown and not tall and not wide and not found:
            found.append(f'reading short of the inset on both axes {left:.1f}/{right:.1f}, {top:.1f}/{foot:.1f}')
        return found
    if top > deep and not on_top and not plot_top and not field_top:
        found.append(f'WR-1 top {top:.1f}')
    # Under a card's items the room left is theirs (WR-4, WR-5: the last cut, or empty under a short list): the item check's.
    if foot > deep and not items and not plot_foot and not field_foot:
        found.append(f'WR-4 foot {foot:.1f}')
    # Item boxes from the card's left edge to its right: the item check's box rule judges them (WR-3), not their ink.
    width = (layout or {}).get('w', w)
    # The owner's exemption of 2026-11-23 (docs/WIDGET-RULES.md, "Fixed size, gap at right"): a list wrapped into lines of
    # fixed cells from the left edge keeps the room past its last whole column, less than one cell, empty at the right
    # edge; its cells' boxes are judged as items reaching the sides are (the item check's box rule).
    if not (items and (spans(items, width) or (kind in WRAPPED and wrapped(items, width)))) and not plot_sides and not field_sides:
        # [S-14810] Columns side by side from the card's left edge, each from its top edge to its foot: the room past the
        # last is theirs, as the room under a list's last row is (WR-4: "or, for items side by side, its right edge"; WR-5:
        # fewer items than room leave it empty), judged by the item check.
        if items and side_by_side(items, layout['h']):
            right = 0.0
        # Rows that leave the problem mark its room at the end run up to it, a gap of 4 between.
        end = min((m['x'] - sizing.SMALL_INSET for m in (layout or {}).get('marks') or []), default=width)
        if left > limit or right - (width - end) > limit:
            found.append(f'WR-3 sides {left:.1f}/{right:.1f}')
    return found


def listed(layout):
    """Whether a card is a list, whose rows keep the owner's list rules (WR-1..WR-6): it shows items, not one that is the card, and
    no graph. Any other keeps the design's rules (WR-171 took the item bases away)."""
    items = [i for i in (layout or {}).get('items') or [] if i.get('t') != 'HeadView']
    return bool(items) and sizing.lone(dict(layout, items=items)) is None and not layout.get('plots')


def plotted(layout, w, h):
    """[S-6754] D6: a graph runs edge to edge at the card's foot, from its left edge or from the end of the reading beside it, over its
    own labels where they stand under it. One that touches no edge stands on the card's inset (bars of days or hours)."""
    plot = plot_box(layout)
    if plot is None:
        return []
    l, t, r, b = plot
    gaps = (l, w - r, h - b)
    across, down = sizing.least_inset(w, h)
    written = [i for k in ('ink', 'texts') for i in layout.get(k) or [] if i.get('t') == 'TextBlock']
    beside = any(i['x'] + i['w'] <= l + EDGE and i['y'] + i['h'] > t and i['y'] < b for i in written + (layout.get('items') or []))
    under = any(i['y'] >= b - TOLERANCE for i in written)
    if min(gaps) <= EDGE:
        fine = (l <= EDGE or beside) and w - r <= EDGE and (h - b <= EDGE or under)
    else:
        fine = l >= across - 1 and w - r >= across - 1 and h - b >= down - 1
    return [] if fine else [f'plot neither edge to edge nor on the inset {l:.1f}..{r:.1f} x {t:.1f}..{b:.1f} of {w:.0f}x{h:.0f}']


def placed(kind, layout, measured, w, h, plot, style=''):
    """Where the content of a card that is no list stands (D6): from the inset at the top left on, the room it leaves under and beside
    it empty; or, one object alone, in the middle. How much room is left is the size check's list, never judged."""
    top, foot, left, right = measured
    found = []
    if transport_alone(kind, layout) and w >= SMALL_FACE:
        return [] if right <= sizing.inset_at(w) + TOLERANCE else [f'reading off the end {left:.1f}/{right:.1f}']
    # Laid by its lines and glyph buttons, not by its letters: a line of 20 has its letters 5 under its top, a glyph its disc 8 round it.
    laid = [(i, 8.0 if i['t'] == 'FontIcon' else 0.0) for k in ('ink', 'texts') for i in (layout or {}).get(k) or [] if i['t'] in ('TextBlock', 'FontIcon')]
    first, last = (top, foot), (left, right)
    if laid:
        first = min(top, min(i['y'] - d for i, d in laid)), min(foot, min(h - i['y'] - i['h'] - d for i, d in laid))
        last = min(left, min(i['x'] - d for i, d in laid)), min(right, min(w - i['x'] - i['w'] - d for i, d in laid))
    lit_foot = (kind, style) in FROM_FOOT and foot <= sizing.inset_at(h) + TOLERANCE
    if first[0] > sizing.inset_at(h) + TOLERANCE and not lit_foot and not (plot and foot <= EDGE) and not alike(top, foot, h) and not alike(*first, h) \
            and abs(first[0] - (LINE - (h - first[1]))) > TOLERANCE:
        found.append(f'content neither from the top nor in the middle {top:.1f}/{foot:.1f}')
    align = layout.get('align', 'center') if layout else 'center'
    if align != 'center':  # [S-6583] the alignment its person set
        found += across(last[0] if align == 'left' else left, last[1] if align == 'right' else right, align, sizing.inset_at(w) + TOLERANCE, w)
    elif last[0] > sizing.inset_at(w) + TOLERANCE and not alike(left, right, w) and not alike(*last, w) and not beside_mark(layout, w):
        found.append(f'content neither from the left nor in the middle {left:.1f}/{right:.1f}')
    return found


def beside_mark(layout, w):
    """Whether the words stand in the middle of the room the problem mark at the end leaves them."""
    inks = [i for k in ('ink', 'texts') for i in (layout or {}).get(k) or []]
    signs = [i for i in inks if i.get('gl') == PROBLEM] + ((layout or {}).get('marks') or [])
    words = [i for i in inks if i['t'] == 'TextBlock' and i.get('gl') is None]
    if not signs or not words:
        return False
    first, last = min(i['x'] for i in words), max(i['x'] + i['w'] for i in words)
    end = min(i['x'] for i in signs)
    return last <= end and alike(first, end - last, w)


def transport_alone(kind, layout):
    """[S-16517] Whether the face is Now playing's transport alone (the owner's exemption: it stands at the right inset):
    a kind the exemption names, every ink it draws inside one of its buttons (no text, time or bar beside them)."""
    if kind not in TRANSPORT_RIGHT or layout is None:
        return False
    ink = layout.get('ink', [])
    buttons = [i for i in ink if i['t'] == 'Button']
    return bool(buttons) and all(any(inside(i, b) for b in buttons) for i in ink)


def side_by_side(items, height):
    """[S-14810] Whether the card's items are columns side by side from its left edge, each its whole height."""
    return any(i['x'] <= EDGE for i in items) and all(i['y'] <= EDGE and i['y'] + i['h'] >= height - EDGE for i in items)


# [S-16438] The kinds the owner's "Fixed size, gap at right" covers (2026-11-23: the weather forecast's Grid style and the
# calendar's year view; then "Fixed, gap at right" for the item base's Grid); no other kind's row of cells may stop short
# of the right edge.
WRAPPED = {'weatherForecast', 'calendar',
           'drives', 'bluetooth', 'deviceBatteries', 'networkAdapters', 'topProcesses',
           'notifications', 'email', 'contacts', 'folder'}


def wrapped(items, width):
    """[S-16438] Whether the card's items are a list wrapped into lines of fixed cells (the forecast's Grid style, the
    calendar's year view) whose room past the last whole column is under one cell: two cells or more of one width from the
    card's left edge (on one line where the card's height reaches only the first: the days after it wrap below its foot),
    the right edge of the widest line less than a cell short of the card's (owner, 2026-11-23: "Fixed size, gap at
    right"). A list shorter than one line keeps its cells too, the rest of the line empty."""
    if len(items) == 1 and items[0].get('cell'):
        # One cell of fixed size from the left edge: a list shorter than one line, the rest of the line empty.
        return items[0]['x'] <= EDGE
    if len(items) < 2:
        return False
    widths = [i.get('fw', i['w']) for i in items]
    cell = max(widths)
    if cell - min(widths) > 1.5 or not any(i['x'] <= EDGE for i in items):
        return False
    reach = max(i['x'] + i.get('fw', i['w']) for i in items)
    if len({round(i['y']) for i in items}) == 1:
        # One line with a cell or more to spare: the list ends there (a line wraps only when it is full), so the room at
        # its right is a short list's, as a short list's room under its last row stays empty ([S-14810]).
        return width - reach >= -EDGE
    return -EDGE <= width - reach < cell


def alike(a, b, side):
    """Whether two bands across from one another are the same: within what the measure may be off by, or a twentieth of the
    card's side (letters stand off the middle of their line's box, further the larger they are)."""
    return abs(a - b) <= max(TOLERANCE, side / 20)


def across(left, right, align, limit, width):
    """[S-14301] The side bands of a reading that fills its card's height, judged by where its alignment puts it: centred,
    the two alike; at the start, the left within the inset and the right free; at the end, the right within it."""
    if align == 'left':
        return [] if left <= limit else [f'reading off the start {left:.1f}/{right:.1f}']
    if align == 'right':
        return [] if right <= limit else [f'reading off the end {left:.1f}/{right:.1f}']
    return [] if alike(left, right, width) else [f'reading off centre sides {left:.1f}/{right:.1f}']


def spans(items, width):
    """Whether the card's item boxes reach both its edges (a list's rows, a row of cells together)."""
    return any(i['x'] <= 0.5 for i in items) and any(i['x'] + i['w'] >= width - 0.5 for i in items)


def texts_in_inset(path, page, kind):
    """[S-14312] Per card, the texts whose ink stands inside the inset: each text box measured on the PNG within its box."""
    layouts = page['cards']
    if classify(kind) == 'windows':
        return [[] for _ in layouts]
    im = np.asarray(Image.open(path).convert('RGBA')).astype(int)
    scale = sizing.raster(im.shape[1], page)
    out = []
    for card in layouts:
        # [S-18720] A face that is its picture edge to edge owns the edge (the picture base's chip and item stand on it).
        if edge_to_edge(picture_box(card), card):
            out.append([])
            continue
        # A graph's own labels are its frame's, a text of an item over it is not.
        owners = (card.get('plots', []) or []) + (card.get('fields', []) or [])
        inks = []
        # A glyph's own text (the FontIcon's template draws it in a TextBlock of its box) is no text.
        glyphs = [g for g in (card.get('ink', []) or []) if g.get('t') == 'FontIcon']
        # The card's own rim (its outline, its antialiased corners) is no ink, as in the measure.
        rim = int(np.ceil(ink.LINE * scale))
        cl, ct = int(round(card['x'] * scale)) + rim, int(round(card['y'] * scale)) + rim
        cr, cb = int(round((card['x'] + card['w']) * scale)) - rim, int(round((card['y'] + card['h']) * scale)) - rim
        for t in (card.get('ink', []) or []) + (card.get('texts', []) or []):
            if t.get('t') != 'TextBlock' or t['w'] <= 0 or t['h'] <= 0:
                continue
            if any(inside(t, o) for o in owners):
                continue
            # [S-18675] A message's words are the message's: its own rules judge them (a line in a card of one line's
            # height stands centred down it, inside its sides), not the inset rule of a face's text.
            if in_message(t, card):
                continue
            if any(all(abs(t[k] - g[k]) <= EDGE for k in ('x', 'y', 'w', 'h')) for g in glyphs):
                continue
            # An item's own box edge on a card edge is the item's: its padding stands there in the inset's place (a row centres
            # its text in its band, a month's cell holds its number in its corner). [S-14314] So is a column's head's (the
            # month's weekday letters, on their column's padding in line with its numbers).
            # An item that is the whole card is the card: its text keeps the card's inset.
            held = [i for i in ([] if sizing.lone(card) else card.get('items', []) or []) + (card.get('heads', []) or []) + bands(card.get('items', []) or [])
                    if inside(t, i)]
            # [S-14810] A text in an item whose list runs on past it to the card's foot (the last item cut there, WR-4), or whose
            # item ends less than the inset over the foot (the room under a short list's last item, WR-5), has the item's own
            # padding or the next item under it, not the inset: the foot is the items' (the item check's).
            items = card.get('items', []) or []
            runs_on = held and (any(i.get('cut') and i['y'] + i['h'] >= card['h'] - EDGE for i in items)
                                or any(i['y'] + i['h'] >= card['h'] - sizing.inset_at(card['h']) for i in held))
            # A list scrolled to bring a later item into sight has its first item cut at the card's top: the top is the items'.
            scrolled = held and any(i.get('cut') and i['y'] <= EDGE for i in items)
            free = {'left': not any(i['x'] <= EDGE for i in held), 'top': not scrolled and not any(i['y'] <= EDGE for i in held),
                    'right': not any(i['x'] + i['w'] >= card['w'] - EDGE for i in held),
                    'foot': not runs_on and not any(i['y'] + i['h'] >= card['h'] - EDGE for i in held)}
            x0, y0 = int(round((card['x'] + t['x']) * scale)), int(round((card['y'] + t['y']) * scale))
            x1, y1 = int(round((card['x'] + t['x'] + t['w']) * scale)), int(round((card['y'] + t['y'] + t['h']) * scale))
            x0, y0, x1, y1 = max(x0, cl), max(y0, ct), min(x1, cr), min(y1, cb)
            sub = im[max(0, y0):max(0, y1), max(0, x0):max(0, x1), :3]
            if sub.size == 0 or x1 <= x0 or y1 <= y0:
                continue
            vals, counts = np.unique(sub.reshape(-1, 3), axis=0, return_counts=True)
            ground = vals[counts.argmax()]
            mask = np.abs(sub - ground).sum(axis=2) > 30
            rows = np.where(mask.any(axis=1))[0]
            cols = np.where(mask.any(axis=0))[0]
            if len(rows) == 0:
                continue
            inks.append((max(0, x0) / scale - card['x'] + cols[0] / scale, max(0, y0) / scale - card['y'] + rows[0] / scale,
                         max(0, x0) / scale - card['x'] + (cols[-1] + 1) / scale, max(0, y0) / scale - card['y'] + (rows[-1] + 1) / scale,
                         free))
        out.append(inset_findings(card['w'], card['h'], inks))
    return out


def bands(items):
    """[S-14314] The rows of items that tile a band together (a month's week of day cells), each as one box: a text laid
    across several of them (a span's chip over the days it covers) stands in their padding as one in a single cell does."""
    rows = {}
    for i in items:
        rows.setdefault((round(i['y'], 1), round(i['h'], 1)), []).append(i)
    out = []
    for row in rows.values():
        row = sorted(row, key=lambda i: i['x'])
        if len(row) > 1 and all(abs(a['x'] + a['w'] - b['x']) <= EDGE for a, b in zip(row, row[1:])):
            out.append({'x': row[0]['x'], 'y': row[0]['y'], 'w': row[-1]['x'] + row[-1]['w'] - row[0]['x'], 'h': row[0]['h']})
    return out + stacks(items)


def stacks(items):
    """[S-14314] The items that stand on one another as one column (a day's hour rows), each run as one box: a text laid
    across two of them (the title of an event that starts on the half hour) stands in their rows as one in a single row
    does. The run carries its last item's cut, so the foot is the items' where the list runs on to it (WR-4, [S-14810])."""
    columns = {}
    for i in items:
        columns.setdefault((round(i['x'], 1), round(i['w'], 1)), []).append(i)
    out = []
    for column in columns.values():
        column = sorted(column, key=lambda i: i['y'])
        run = [column[0]]
        for i in column[1:] + [None]:
            if i is not None and abs(run[-1]['y'] + run[-1]['h'] - i['y']) <= EDGE:
                run.append(i)
                continue
            if len(run) > 1:
                out.append({'x': run[0]['x'], 'y': run[0]['y'], 'w': run[0]['w'],
                            'h': run[-1]['y'] + run[-1]['h'] - run[0]['y'], 'cut': any(r.get('cut') for r in run)})
            run = [i]
    return out


def inside(box, owner):
    """Whether a text's box stands within an owner's (a plot's, a field's), its edges included."""
    return (box['x'] >= owner['x'] - EDGE and box['y'] >= owner['y'] - EDGE
            and box['x'] + box['w'] <= owner['x'] + owner['w'] + EDGE and box['y'] + box['h'] <= owner['y'] + owner['h'] + EDGE)


def in_message(text, card):
    """[S-18675] Whether a text stands in one of the card's messages (scripts/messages.py judges those)."""
    return any(inside(text, m) for m in card.get('messages', []) or [] if 'w' in m)


def with_rings(card, layout):
    """[S-14301] The card's measure with its rings counted as ink: a ring's track at its thinnest (a countdown's ring in
    its least card) is fainter than the measure's threshold, so the pixels see the value's arc alone and call a centred
    ring off centre. The dump's box of every ellipse drawn is ink where the pixels stop short of it."""
    w, h, top, foot, left, right = card
    if top is None:
        return card
    for e in (layout or {}).get('ink', []) or []:
        if e.get('t') == 'Ellipse' and e['w'] > 0 and e['h'] > 0:
            left, top = min(left, e['x']), min(top, e['y'])
            right, foot = min(right, w - e['x'] - e['w']), min(foot, h - e['y'] - e['h'])
    return w, h, top, foot, left, right


def inset_findings(w, h, inks):
    """[S-14312] The texts' ink boxes (left, top, right, bottom in the card's DIPs) that stand inside the inset of their side:
    the least the design lets a box of this size have (sizing.least_inset, the size check's), less what the measure may be off by."""
    across, down = (inset - sizing.allowance(inset) for inset in sizing.least_inset(w, h))
    floors = {'left': across, 'top': down, 'right': across, 'foot': down}
    found = []
    for l, t, r, b, *rest in inks:
        free = rest[0] if rest else {}
        bands = {'left': l, 'top': t, 'right': w - r, 'foot': h - b}
        near = [f'{edge} {band:.1f}' for edge, band in bands.items() if band < floors[edge] and free.get(edge, True)]
        if near:
            found.append('text in the inset ' + ', '.join(near))
    return sorted(set(found))


def sets():
    """The size sets every state is drawn at, by their labels."""
    return [(size, size) for size in SIZES]


def check(kind, looks, drawn, out):
    """[S-14341] Judges a kind's renders, drawn once for every check (scripts/renders.py), linked into <out>/png;
    [S-14814] every state in its default style and every other style (`looks`: (state, style) pairs)."""
    lines = []
    for state, style in looks:
        for label, sizes in sets():
            job = renders.Job(kind, state, sizes, style=style)
            state_label = job.label
            png = os.path.join(out, 'png', f'{kind}.{state_label}.{label}.png')
            layout_path = png + '.layout.json'
            result = drawn[job]
            renders.place(result, png)
            if result.timed_out or not os.path.exists(png):
                lines.append((kind, state_label, label, '-', '-', '-', ['render failed' if not result.timed_out else 'render timed out']))
                continue
            if not os.path.exists(layout_path):
                lines.append((kind, state_label, label, '-', '-', '-', ['render wrote no layout']))
                continue
            with open(layout_path, encoding='utf-8') as f:
                page = json.load(f)
            natural = next(((c['w'], c['h']) for c in page['cards'] if c['tier'] == 'natural'), None)
            measured = measure(png, page)
            for card, layout, inset in zip(measured, page['cards'], texts_in_inset(png, page, kind)):
                w, h, top, foot = card[:4]
                box = f'{w:.0f}x{h:.0f}'
                fmt = lambda v: '-' if v is None else f'{v:.1f}'
                lines.append((kind, state_label, label, box, fmt(top), fmt(foot), judge(kind, card, layout, style, natural) + inset))
    return lines


def self_test():
    """The judge's rules on made-up cards (w, h, top, foot, left, right), each a case the renders met."""
    def card(w, h, top, foot, left, right, **layout):
        return (w, h, top, foot, left, right), dict({'w': w, 'h': h, 'items': [], 'plots': []}, **layout)

    cases = [
        # [S-14301] A reading that fills the height stands where its alignment puts it.
        ('recycleBin left in a wide card, its card centred', card(600, 200, 12, 12, 11.3, 423), [], False),
        ('the same reading at the start of a card aligned left', card(600, 200, 12, 12, 11.3, 423, align='left'), [], False),
        ('a reading aligned left off the start', card(600, 200, 12, 12, 40, 300, align='left'), [], True),
        ('a reading aligned right at the end', card(600, 200, 12, 12, 300, 12, align='right'), [], False),
        ('a reading aligned right standing at the start', card(600, 200, 12, 12, 12, 300, align='right'), [], True),
        ('a centred reading', card(600, 200, 12, 12, 150, 152), [], False),
        # [S-14301] A ring whose faint track the pixels miss: the dump's ellipse is ink, the ring centred.
        ('a ring seen by its arc alone, its ellipse centred', card(104, 103.3, 12, 12, 24.7, 12,
                                                              ink=[{'t': 'Ellipse', 'x': 12.3, 'y': 12, 'w': 79.3, 'h': 79.3}]), [], False),
        ('a ring off centre, its ellipse too', card(104, 103.3, 12, 12, 24.7, 12,
                                               ink=[{'t': 'Ellipse', 'x': 24.7, 'y': 12, 'w': 67.3, 'h': 79.3}]), [], True),
        ('a centred reading, its card aligned centre', card(600, 200, 12, 12, 150, 152, align='center'), [], False),
        # Down it is always centred, whatever the alignment.
        ('a width-held reading centred down', card(300, 164, 30, 31, 12, 12, align='left'), [], False),
        ('a width-held reading high', card(300, 164, 42.7, 58, 12, 12, align='left'), [], True),
        # [S-6754] A plot edge to edge is the card's sides too: a chart's "No data yet" over a flat zero line.
        ('a graph whose plot spans the card', card(330, 130, 12.7, 0, 12.7, 254.7,
                                                   plots=[{'x': 0, 'y': 0, 'w': 330, 'h': 130}]), [], False),
        ('a graph whose plot stops short', card(330, 130, 12.7, 0, 12.7, 254.7,
                                                plots=[{'x': 0, 'y': 0, 'w': 300, 'h': 130}]), [], True),
        # [S-17601] A graph under its item: the plot from the item's foot to the card's foot and both edges.
        ('a graph under its item', card(300, 120, 12, 0, 12, 12, items=[{'x': 0, 'y': 0, 'w': 300, 'h': 60}],
                                        plots=[{'x': 0, 'y': 60, 'w': 300, 'h': 60}]), [], False),
        ('bars on the inset', card(300, 100, 12, 12, 12, 12, plots=[{'x': 110, 'y': 12, 'w': 178, 'h': 76}]), [], False),
        ('bars between the inset and the edge', card(300, 100, 12, 12, 12, 6, plots=[{'x': 110, 'y': 12, 'w': 184, 'h': 76}]), [], True),
        ('a graph over the labels under it', card(300, 160, 12, 8, 0, 0, plots=[{'x': 0, 'y': 100, 'w': 300, 'h': 38}],
                                                  ink=[{'t': 'TextBlock', 'x': 12, 'y': 140, 'w': 30, 'h': 16}]), [], False),
        ('a line from the inset, its letters 5 under its top', card(240, 120, 17.3, 72, 12, 90,
                                                                    ink=[{'t': 'TextBlock', 'x': 12, 'y': 12, 'w': 90, 'h': 20}]), [], False),
        ('a glyph in its faint disc', card(240, 120, 20, 76, 20, 130, ink=[{'t': 'FontIcon', 'x': 20, 'y': 20, 'w': 16, 'h': 16}]), [], False),
        ('one line in the middle of the top 60', card(240, 120, 24.7, 80.7, 12, 90,
                                                      ink=[{'t': 'TextBlock', 'x': 12, 'y': 20, 'w': 90, 'h': 20}]), [], False),
        ('words in the middle of what the problem mark leaves', card(80, 20, 4, 4, 24.7, 6.7, ink=[
            {'t': 'TextBlock', 'x': 24.7, 'y': 2, 'w': 12, 'h': 16, 'tx': '9'}, {'t': 'TextBlock', 'x': 58, 'y': 2, 'w': 16, 'h': 16, 'gl': 'E7BA'}]), [], False),
        # Room the design leaves (the coordinator's ruling, 2026-12-24): under a short list, at air's foot, at music's right before its next form.
        ('a short list, the room under its last row empty', card(300, 300, 8, 214, 12, 12,
                                                                 items=[{'t': 'ItemView', 'g': 0, 'x': 0, 'y': 40.0 * n, 'w': 300, 'h': 40} for n in range(2)]), ['contacts'], False),
        ('air from 100 to 150 high, its foot bare', card(240, 150, 12, 62, 12, 40), ['airQuality'], False),
        ('music before its next form, 29 % bare at the right', card(200, 60, 12, 12, 12, 58), ['music'], False),
        ('content low in its card', card(300, 100, 40, 12, 12, 40), [], True),
        ('content off its left', card(300, 100, 12, 12, 80, 12), [], True),
        ('a graph a gap under its item', card(300, 120, 12, 0, 12, 12, items=[{'x': 0, 'y': 0, 'w': 300, 'h': 60}],
                                              plots=[{'x': 0, 'y': 70, 'w': 300, 'h': 50}]), [], False),
        ('a graph under its item short of the foot', card(300, 120, 12, 0, 12, 12, items=[{'x': 0, 'y': 0, 'w': 300, 'h': 60}],
                                                          plots=[{'x': 0, 'y': 60, 'w': 300, 'h': 40}]), [], True),
        # [S-14810] A forecast's 14 days as columns from the left edge in a card wider than them: the room past the last.
        ('columns side by side, fewer than the room', card(900, 300, 12, 12, 11.3, 74,
                                                            items=[{'x': 60.0 * n, 'y': 0, 'w': 60, 'h': 300} for n in range(14)]), [], False),
        ('columns short of the left edge', card(900, 300, 12, 12, 30, 74,
                                                items=[{'x': 20 + (60.0 * n), 'y': 0, 'w': 60, 'h': 300} for n in range(14)]), [], True),
        ('cells of a grid line short of the right edge', card(900, 300, 12, 12, 20, 260,
                                                              items=[{'x': 110.0 * n, 'y': 0, 'w': 110, 'h': 80} for n in range(6)]), [], True),
        # [S-16438] The owner's "Fixed size, gap at right" (2026-11-23): days of 80 wrapped on lines, 40 short of the right.
        ('a wrapped grid of fixed cells, less than a cell at the right', card(520, 600, 12, 12, 20, 52,
                                                                            items=[{'x': 80.0 * (n % 6), 'y': 100.0 * (n // 6), 'w': 80, 'h': 100} for n in range(14)]), ['weatherForecast'], False),
        ('a wrapped grid the height shows one line of', card(350, 100, 12, 12, 20, 50,
                                                             items=[{'x': 80.0 * n, 'y': 0, 'w': 80, 'h': 100} for n in range(4)]), ['weatherForecast'], False),
        # [S-16438] One adapter as a Grid cell at the left of a wide card: a list shorter than one line.
        ('one fixed cell at the left of a wide card', card(840, 320, 8, 150, 8, 700,
                                                           items=[{'x': 0, 'y': 0, 'w': 140, 'h': 160, 'cell': True}]), ['networkAdapters'], False),
        ('one item that is no cell, short of the right edge', card(840, 320, 8, 150, 8, 700,
                                                                   items=[{'x': 0, 'y': 0, 'w': 140, 'h': 160}]), ['networkAdapters'], True),
        ('a grid of two cells, a list shorter than a line', card(900, 300, 12, 12, 10, 630,
                                                             items=[{'x': 130.0 * n, 'y': 0, 'w': 130, 'h': 80} for n in range(2)]), ['drives'], False),
        ('a wrapped grid a whole cell short of the right', card(600, 600, 12, 12, 20, 132,
                                                                items=[{'x': 80.0 * (n % 6), 'y': 100.0 * (n // 6), 'w': 80, 'h': 100} for n in range(14)]), ['weatherForecast'], True),
        ('a wrapped grid short of the left edge', card(520, 600, 12, 12, 40, 32,
                                                       items=[{'x': 20 + 80.0 * (n % 6), 'y': 100.0 * (n // 6), 'w': 80, 'h': 100} for n in range(14)]), ['weatherForecast'], True),
        ('a wrapped-looking grid in a kind the owner did not grant it', card(520, 600, 12, 12, 20, 52,
                                                                          items=[{'x': 80.0 * (n % 6), 'y': 100.0 * (n // 6), 'w': 80, 'h': 100} for n in range(14)]), ['recycleBin'], True),
        # A card with nothing drawn is a finding at every height (WR-89: no graph-only strip, the one-cell allowance gone).
        ('a one-cell card with a plot and no ink', card(200, 10, None, None, None, None,
                                                        plots=[{'x': 0, 'y': 0, 'w': 200, 'h': 10}]), [], True),
        ('a one-cell card with no plot and no ink', card(200, 10, None, None, None, None), [], True),
        ('a tall card with a plot and no ink', card(200, 60, None, None, None, None,
                                                    plots=[{'x': 0, 'y': 0, 'w': 200, 'h': 60}]), [], True),
        # [S-14303] A note's text from the top of its editor, the editor the card's sides and foot.
        ('a short note in its editor', card(520, 600, 12, 416.7, 12, 14, fields=[{'x': 0, 'y': 34, 'w': 520, 'h': 566}]), [], False),
        ('a drawing low on its pad', card(384, 160, 34, 14, 8, 12.7, fields=[{'x': 0, 'y': 0, 'w': 384, 'h': 160}]), [], False),
        ('a pad over its toolbar', card(384, 160, 34, 14, 8, 12.7, fields=[{'x': 0, 'y': 0, 'w': 384, 'h': 120}]), [], False),
        ('an editor 8 in from the sides', card(330, 130, 12, 12, 12, 14, fields=[{'x': 8, 'y': 32, 'w': 314, 'h': 98}]), [], True),
        # [S-14304] The next meeting's title cut at the width it was given: "Design review:..." 39 from the end.
        ('a title cut to its width', card(350, 70, 12, 12, 15.3, 39.3, cuts=[{'x': 12, 'y': 0, 'w': 301.7, 'h': 56}]), [], False),
        ('a cut line under a wider one', card(350, 70, 12, 12, 15.3, 39.3, cuts=[{'x': 12, 'y': 0, 'w': 200, 'h': 56}]), [], False),
        ('a short title, not cut', card(350, 70, 12, 12, 15.3, 39.3), [], False),
        ('a centred name cut on its second line', card(200, 200, 12, 12, 36.7, 36.0, cuts=[{'x': 30, 'y': 120, 'w': 140, 'h': 60}]), ['power'], False),
        ('an editor short of the foot', card(520, 600, 12, 416.7, 12, 14, fields=[{'x': 0, 'y': 34, 'w': 520, 'h': 400}]), [], True),
        # [S-14305] [S-17153] A tile, judged down alone; the clock and the date are readings as any other's.
        ('a tile centred both ways', card(100, 100, 30, 30, 30, 30), ['quickToggle'], False),
        ('a tile off centre down', card(100, 100, 20, 40, 30, 30), ['quickToggle'], True),
        ('a tile whose face fills its width', card(160, 100, 30, 31, 12, 12), ['quickToggle'], False),
        ('a tile whose face fills its height, centred', card(116, 116, 12, 12, 34.7, 36.7), ['quickToggle'], False),
        ('a tile whose face stands off centre across, its name short', card(232, 232, 12, 12.7, 60.7, 50), ['power'], False),
        ('a clock line the width stops', card(600, 200, 50, 51, 12, 13), ['clock'], False),
        ('a clock line the height stops, centred', card(900, 160, 12, 12, 200, 201, align='center'), ['clock'], False),
        ('a clock line the height stops, aligned left but centred', card(900, 160, 12, 12, 200, 201, align='left'), ['clock'], True),
        ('a short date line in a wide card', card(600, 200, 50, 50, 150, 150), ['date'], False),
        # A kind on an item base at its natural size: its lead's glyph inside its box, its tile's reading over its name.
        ('a date on the row item', card(220, 60, 17.3, 15.3, 17.3, 12.7, items=[{'x': 0, 'y': 0, 'w': 220, 'h': 60}], tier='natural'), ['date'], False),
        ('a clock on the tile', card(110, 100, 12.0, 50.0, 12, 12, items=[{'x': 0, 'y': 0, 'w': 110, 'h': 100}], tier='natural'), ['clock'], False),
        # [S-14305] [S-20191] A tile kind on an item base: its one row at the top of a taller card, the room under it empty.
        ('a power button on the thin row in a taller card', card(330, 130, 7.3, 106.7, 14, 265.3,
                                                                 items=[{'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 330, 'h': 30}]), ['power@thin'], False),
        ('a quick setting on the switch row in a taller card', card(330, 130, 4.0, 106.0, 12, 12,
                                                                    items=[{'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 330, 'h': 30}]), ['quickToggle@switch'], False),
        # [S-22804] The light bar along the foot, on that style alone, and only where it stands there.
        ('a quick setting over its light bar', card(400, 400, 162, 12, 12, 12), ['quickToggle@bar'], False),
        ('a light bar off the foot', card(400, 400, 162, 60, 12, 12), ['quickToggle@bar'], True),
        ('content at the foot in another style', card(400, 400, 162, 12, 12, 12), ['quickToggle@button'], True),
        # [S-21174] A day's blocks on the foot, on that style alone, and only where they stand there.
        ('blocks from the foot', card(60, 60, 17.3, 7.3, 8, 8), ['habitHistory@blocks'], False),
        ('blocks off the foot', card(400, 400, 162, 60, 12, 12), ['habitHistory@blocks'], True),
        ('a power button\'s face, no item, at the top of a taller card', card(330, 130, 7.3, 106.7, 14, 265.3), ['power'], False),
        # [S-16514] A face that is its picture edge to edge (now playing's cover alone, a placeholder fill with its glyph in
        # the middle); a picture inside the card waives nothing.
        ('a cover alone edge to edge', card(160, 160, 50, 50, 50, 50, pictures=[{'x': 0, 'y': 0, 'w': 160, 'h': 160}]), ['music'], False),
        ('a cover square inside the card', card(352, 120, 40, 12, 12, 12, pictures=[{'x': 12, 'y': 12, 'w': 96, 'h': 96}]), ['music'], True),
        # [S-18720] The picture base's face: its picture over the whole card, or over its item under it; by the face, any kind.
        ('a picture base edge to edge, its item over the foot', card(320, 180, 8, 0, 8, 12, pictures=[{'x': 0, 'y': 0, 'w': 320, 'h': 180}],
                                                                pictureBase=[{'over': True, 'foot': {'x': 0, 'y': 150, 'w': 320, 'h': 30}}]), ['anyPicture'], False),
        ('a picture base with its item under the picture', card(320, 180, 0, 0, 0, 12, pictures=[{'x': 0, 'y': 0, 'w': 320, 'h': 150}],
                                                                pictureBase=[{'over': False, 'foot': {'x': 0, 'y': 150, 'w': 320, 'h': 30}}]), ['anyPicture'], False),
        ('a picture base whose picture stops short of the card, off its middle', card(320, 180, 20, 60, 20, 20, pictures=[{'x': 20, 'y': 20, 'w': 280, 'h': 140}],
                                                                       pictureBase=[{'over': True}]), ['anyPicture'], True),
    ]
    # [S-15675] A held stacked clock at 520 x 600: "10" over "42 AM", its template "88" over "88 AM" (round under the
    # baseline) centred; the drawn "42" sits flat, higher. Read by its template's ink down it is centred; a template
    # standing off centre is still a finding; a hold with no ink measured down is read by the drawn ink.
    stacked = {'x': 30, 'y': 0, 'w': 460, 'h': 588, 'ink': {'x': 30, 'y': 10.7, 'w': 460, 'h': 600 - 21.4}}
    cases += [
        ('a held stacked clock, flat figures over the foot of its template',
         ((520, 600) + held(520, 600, 10.7, 25.0, 30, 30, [stacked]), {'w': 520, 'h': 600, 'items': [], 'plots': []}), ['clock'], False),
        ('a held stacked clock whose template stands off centre',
         ((520, 600) + held(520, 600, 40.7, 95.0, 30, 30, [dict(stacked, ink={'x': 30, 'y': 40.7, 'w': 460, 'h': 600 - 135.7})]),
          {'w': 520, 'h': 600, 'items': [], 'plots': []}), ['clock'], True),
        ('a hold with no ink down: the drawn ink',
         ((520, 600) + held(520, 600, 40.7, 95.0, 30, 30, [{'x': 30, 'y': 0, 'w': 460, 'h': 588}]),
          {'w': 520, 'h': 600, 'items': [], 'plots': []}), ['clock'], True),
    ]
    # [S-16517] Now playing's transport alone stands at the right inset (the owner, 2026-11-23); its buttons' marks only.
    play = [{'t': 'Button', 'x': 412, 'y': 12, 'w': 176, 'h': 176}, {'t': 'FontIcon', 'x': 449.7, 'y': 49.7, 'w': 100.6, 'h': 100.6}]
    words = [{'t': 'TextBlock', 'x': 100, 'y': 80, 'w': 200, 'h': 40}]
    cases += [
        ('the music transport alone at the right inset', card(600, 200, 12, 12, 412, 12, ink=play), ['music'], False),
        ('the music transport alone short of the right inset', card(600, 200, 12, 12, 380, 44, ink=play), ['music'], True),
        ('another kind\'s buttons alone at the right inset', card(600, 200, 12, 12, 412, 12, ink=play), ['recycleBin'], True),
        ('the music transport with a text, off centre', card(600, 200, 12, 12, 100, 12, ink=play + words), ['music'], True),
    ]
    # [S-14312] The lower bound: a text's ink inside the inset; a box reaching the edge with its ink inset is fine.
    for name, inks, finds in [
        ('the quote cut at 4 from the edge', [(12, 60, 326, 76)], True),
        ('a title on its inset', [(12, 12, 200, 30)], False),
        ('a label 6 under the top', [(40, 6, 120, 20)], False),
        ('a text whose ink stands 9 from the foot', [(12, 100, 80, 121)], False),
        ('a row of 30 whose text stands 7 from the top, the row on the edge', [(12, 7, 120, 23, {'top': False, 'foot': False})], False),
        ('a row text 4 from the start, the row short of the start', [(4, 7, 120, 23, {'top': False, 'foot': False})], True),
        ('a month cell number 4 from the start, the cell on the edge', [(4, 7, 20, 23, {'left': False, 'top': False})], False),
        # [S-14314] A weekday letter in its column's head, the head on the start edge; the same letter in no head.
        ('a weekday letter 4 from the start in its column head', [(4, 30, 20, 42, {'left': False})], False),
        ('a weekday letter 4 from the start in no head', [(4, 30, 20, 42)], True),
    ]:
        cases.append((name, None, inks, finds))
    # [S-14314] A chip spanning three day cells of the last week, 4 from the foot: in the week's band.
    week = [{'x': 86.0 * n, 'y': 410, 'w': 86.0, 'h': 70} for n in range(7)]
    chip = {'x': 180, 'y': 460, 'w': 110, 'h': 16}
    if not any(inside(chip, b) for b in bands(week)) or any(inside(chip, i) for i in week):
        failed_bands = 1
        print('FAIL a chip spanning cells stands in their band')
    else:
        failed_bands = 0
    # [S-18675] A message's line under a header: its words are the message's, the header's are the face's.
    under = {'messages': [{'x': 0, 'y': 40, 'w': 220, 'h': 30, 'form': 'line'}]}
    if not in_message({'x': 60, 'y': 45, 'w': 124, 'h': 20}, under) or in_message({'x': 12, 'y': 12, 'w': 39, 'h': 28}, under) \
            or in_message({'x': 60, 'y': 45, 'w': 124, 'h': 20}, {'messages': []}):
        failed_bands += 1
        print('FAIL a text in a message is the message\'s alone')
    # [S-14314] An event's title across two hour rows of a day, the last row cut at the foot: in the rows' one column.
    hours = [{'x': 0, 'y': 40 + 30 * n, 'w': 300, 'h': 30} for n in range(4)] + [{'x': 0, 'y': 160, 'w': 300, 'h': 4, 'cut': True}]
    title = {'x': 62, 'y': 145, 'w': 90, 'h': 16}
    apart = [dict(hours[0]), dict(hours[2])]
    if (any(inside(title, i) for i in hours) or not any(inside(title, b) and b.get('cut') for b in stacks(hours))
            or stacks(apart) or stacks(hours[:1])):
        failed_bands += 1
        print('FAIL a title across two stacked rows stands in their column')
    # [S-18675] A state card: the message judged by its rules, not as a list's first item on the top edge.
    stack = {'form': 'stack', 'glyph': {'x': 134, 'y': 49, 'w': 32, 'h': 32}, 'sentence': {'x': 100, 'y': 89, 'w': 100, 'h': 20},
             'action': {'x': 120, 'y': 121, 'w': 60, 'h': 28}}
    cases += [
        ('a message centred in its card', card(300, 198, 49, 49, 100, 100, messages=[stack]), ['email'], False),
        ('a message on the card top', card(300, 300, 49, 151, 100, 100, messages=[stack]), ['email'], True),
        ('a message with its action cut', card(300, 198, 49, 49, 100, 100, messages=[dict(stack, actionCut=True)]), ['email'], True),
    ]
    # [S-20603] [S-20604] The inset of a small side, an item that is its card, a graph under its natural size.
    whole = [{'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 60, 'h': 60}]
    small = [
        ('a reading in the middle of a small card', card(60, 60, 20, 21, 12, 13, items=whole), 'cpu', None, False),
        ('a reading at the top of a small card', card(60, 60, 8, 34, 12, 13, items=whole), 'cpu', None, False),
        ('a reading small in a large card', card(60, 60, 22, 22, 20, 20, items=whole), 'cpu', (30, 30), False),
        ('a reading smaller than its natural, off both insets', card(60, 60, 22, 22, 20, 20, items=whole), 'cpu', (300, 60), False),
        ('a graph under its natural with its reading alone', card(60, 60, 12, 12, 12, 12, items=whole), 'cpuHistory', (300, 120), False),
        ('a graph from its natural up with no plot', card(400, 200, 12, 12, 12, 12), 'cpuHistory', (300, 120), True),
        ('a graph beside its reading', card(600, 20, 2, 0, 2, 0, items=[{'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 100, 'h': 20}],
                                            plots=[{'x': 100, 'y': 0, 'w': 500, 'h': 20}]), 'cpuHistory', None, False),
    ]
    for name, (measured, layout), kind, natural, finds in small:
        found = judge(kind, measured, layout, '', natural)
        if bool(found) != finds:
            failed_bands += 1
            print(f'FAIL {name}: {found}')
    for name, side, near, finds in [('a text 2 in at 20', 20, 2, False), ('a text 1 in at 20', 20, 1, True), ('a text 5 in at 60', 60, 5, False), ('a text 5 in at 120', 120, 5, True)]:
        if bool(inset_findings(side, side, [(near, near, side - near - 3, side - near - 3)])) != finds:
            failed_bands += 1
            print(f'FAIL {name}')
    failed = failed_bands
    for name, card_layout, kinds, finds in cases:
        if card_layout is None:
            found = inset_findings(330, 130, kinds)
            if bool(found) != finds:
                failed += 1
                print(f'FAIL {name}: {found}')
            continue
        measured, layout = card_layout
        kind = kinds[0] if kinds else 'anyHistory' if layout['plots'] else 'notes' if layout.get('fields') else 'recycleBin'
        kind, _, style = kind.partition('@')
        found = judge(kind, measured, layout, style, measured[:2] if layout.get('tier') == 'natural' else None)
        if bool(found) != finds:
            failed += 1
            print(f'FAIL {name}: {found}')
    print(f'gap-check self-test: {len(cases) - failed} of {len(cases)} passed')
    sys.exit(1 if failed else 0)


def main():
    if '--self-test' in sys.argv[1:]:
        self_test()
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    ap = argparse.ArgumentParser()
    renders.add_arguments(ap)
    ap.add_argument('--out', default=os.path.join(root, 'TestResults', 'gap-check'))
    a = ap.parse_args()
    shared = renders.open_renders(a)
    kinds, _ = renders.pick(a, shared)
    os.makedirs(os.path.join(a.out, 'png'), exist_ok=True)
    looks = shared.looks(kinds)
    drawn = shared.render([renders.Job(k, s, sizes, style=st) for k in kinds for s, st in looks[k] for _, sizes in sets()])
    rows = []
    for k in kinds:
        rows.extend(check(k, looks[k], drawn, a.out))
    findings = [r for r in rows if r[6]]
    with open(os.path.join(a.out, 'gaps.md'), 'w', encoding='utf-8') as f:
        f.write('| kind | state | set | card (DIP) | top | foot | findings |\n|---|---|---|---|---|---|---|\n')
        for k, s, label, box, top, foot, fs in rows:
            f.write(f'| {k} | {s or "default"} | {label} | {box} | {top} | {foot} | {"; ".join(fs)} |\n')
    with open(os.path.join(a.out, 'gaps.json'), 'w', encoding='utf-8') as f:
        json.dump([{'kind': k, 'state': s or 'default', 'set': label, 'card': box, 'top': top, 'foot': foot, 'findings': fs}
                   for k, s, label, box, top, foot, fs in rows], f, indent=1)
    with open(os.path.join(a.out, 'findings.txt'), 'w', encoding='utf-8') as f:
        for k, s, label, box, top, foot, fs in findings:
            f.write(f'{k}\t{s or "default"}\t{label}\t{box}\t{"; ".join(fs)}\n')
    print(f'gap-check: {len(findings)} findings in {len({r[0] for r in findings})} of {len(kinds)} kinds, {len(rows)} cards measured'
          f' ({shared.drawn} renders drawn in {shared.seconds:.0f} s, the rest from the cache)')
    for k, s, label, box, top, foot, fs in findings[:200]:
        print(f'  {k}\t{s or "default"}\t{label}\t{box}\t{"; ".join(fs)}')
    renders.swept(a)
    sys.exit(1 if findings else 0)


if __name__ == '__main__':
    main()
