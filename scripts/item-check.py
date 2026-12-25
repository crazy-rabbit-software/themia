"""[S-12831] [S-14813] The item check: the owner's rules on a widget's items (docs/WIDGET-RULES.md WR-1..WR-6), measured
on the item boxes the render lays out, every kind, every state its renders offer, at the size matrix (21 boxes from
20 x 20 to 800 x 800, [S-20606]), at its range, and cell by cell round its natural (`--sizes steps`: one to five cells more
and fewer on each axis and odd heights of 11, 13 and 17 cells, [S-14500]). Needs a Debug build of the app.

usage: python scripts/item-check.py --exe <Themia.exe> [--changed [range] | --kinds a,b | --all] [--out <dir>]
                                    [--sizes s1;s2] [--jobs 2] [--timeout 120] [--cache <dir>]
       python scripts/item-check.py --self-test   # the judge's rules on made-up cards, no render

The kinds: what a change touches (`--changed`, the default), `--kinds` or `--all`, their states from the build's
catalog; the renders come from the one cached pass every check shares (scripts/renders.py, [S-14341] [S-14342]).
[S-14814] Every state in the kind's default style, and every other style it has (the catalog's `styles`) in its first
state: a style's items (a forecast's grid, a folder's tiles) are judged as the default's.
Each render is drawn with `--render widget <kind> <png> --sizes <s> --transparent [--state <s>] [--style <s>] --layout-json <json>`: the
JSON holds every card's box, its grid pitch, its items (rows, cells, tiles: `ItemMark`) as they show in it, grouped by
the panel that lays them, and the ink outside every item.

[S-20604] An item that is alone in its card (a reading, a tile, a list's headline: `sizing.lone`) is the card: it takes its form
from the card's size, so nothing below is asked of it; what it shows at that size is the size check's
(scripts/size-check.py). So is the one item over or beside a graph: its size is its form's. For every group of items it judges:

- WR-3 edge to edge: the items of a column (a list) run from the card's left edge to its right edge; the items of a
  list beside its picture or in one of a wide card's halves runs to what stands beside it; the items of a
  row (a strip, a week's days) start on the card's left edge (WR-4: the last one its right edge reaches is cut by it,
  fewer leave the room past the last empty); a grid's rows do both. A reading with its graph beside it ends on the graph.
- WR-2 touching: along the axis they repeat, each item starts where the one before it ends (no gap, no overlap). Neither this nor
  one size is asked of a day's blocks on its hours (`TIMED`), which are as high as they last.
- WR-1 / WR-5 nothing above the first item: the first item of a column stands on the card's top edge, or directly
  under what stands over it in the card (a tool line, a search box: the ink outside the items right over it), at most the
  family's small gap of 4 under it. A list's
  add row is its foot, not a first item (WR-110, 2026-12-17: "add task should be sticked to the bottom"): one item alone
  under a list's items, on the card's foot; the room over it is the list's.
- WR-4 / WR-6 one fixed size, rows, headings and the lines between rows each among themselves (owner, 2026-11-20: "the widget items should actually have a fixed size. then when you
  change the height of a widget the items should not grow or shrink to fit all the way from the top to the bottom, they
  should just keep their size and the last item will be cutoff to some extent then."): the items of a group are alike,
  to a device pixel (a cut item by its whole box, the dump's `fw`/`fh`); a family row (its optimal dumped as `o`: its
  natural in whole grid cells) is its optimal to a device pixel, never stretched and never shrunk. A fence's icon
  boxes are desktop icons ("Desktop icons keep Windows' look"): whole boxes from the body's top-left, the cells past its
  icons (the sliver a box does not fill, the boxes no icon stands in) the desktop's empty grid.
- WR-4 / WR-5 only the last item is cut: along the axis they repeat, the last item may be cut by the card's foot (its
  right edge for a row of items) or by its list's viewport, the first by a list scrolled to bring a later item into
  sight; any other item cut is a finding, and so is a cut item of which less than a third shows ([S-14810]: it is not
  drawn). The band under the last
  item is the card's: empty room (a list shorter than its card) or the cut item, never judged as leftover.
- no mark outside the items (a status glyph, a busy ring) stands over an item's text (a stale facts list's warning
  over its first value); [S-14317] the text is its letters' box where the dump writes it (`ink`), not the side bearings
  and leading round them.

[S-18720] A card on the picture base (the dump's `pictureBase`: its picture, the foot item's room, over the picture on the
scrim or under it, and its chip) is judged by the base's rules, by its face, never by a kind's name. The picture is the
card's content (docs/WIDGET-RULES.md "Exemptions": a picture filling the card meets WR-1..WR-4 by that picture), so the
room over the base's item, or the picture behind it, is the picture's, never "space above the first item", and the
picture is no mark over the item's text (ink the dump marks `pic`). Still findings on such a card: the picture (with the
item's room) short of an edge of the card; a chip or any other mark over the item's text; the item's text outside its room (the scrim) or the card; the item not at the card's foot (room
between it and the foot), not edge to edge, or cut. A picture card that shows no item has nothing to judge.

Writes <out>/items.json (every kind x state x size x card x group with its findings), <out>/items.md (the findings),
and exits 1 on any finding.
"""
import argparse
import json
import os
import sys

import messages
import renders
import sizing

TOL = sizing.TOL
PX = 1.0 + TOL  # DIP: items on whole pixels at a fractional scale differ by a pixel at most
SIZES = ['matrix', 'steps', 'range']
# Kinds whose items are blocks on a day's hours. The dump does not say that an item stands on a time axis, so the kind's name has to.
TIMED = {'calendarDay'}
# The kinds whose card is a month's page, a week a line.
MONTHS = {'calendar'}
WEEK = 7


def near(a, b):
    return abs(a - b) <= TOL


def axis_of(items):
    if len(items) == 1:
        # [S-16438] One cell of fixed size (the item base's Grid or Row list with one item) is a short line of cells, the
        # room at its right the list's (owner, 2026-11-23: "Fixed, gap at right"; [S-14810]: fewer items leave room).
        return 'row' if items[0].get('cell') else 'column'
    xs = {round(i['x']) for i in items}
    ys = {round(i['y']) for i in items}
    if len(xs) == 1 and all(near(i['w'], items[0]['w']) for i in items):
        # [S-18646] A grid of fixed cells one column wide (a narrow card's tiles) is a grid: its room at the right the list's.
        return 'grid' if items[0].get('cell') else 'column'
    if len(ys) == 1 and all(near(i['h'], items[0]['h']) for i in items):
        return 'row'
    return 'grid'


def full_h(i):
    """An item's whole height: a cut item's box before its clip (the dump's `fh`), else its shown height."""
    return i.get('fh', i['h'])


def full_w(i):
    return i.get('fw', i['w'])


def footed(items, card, groups, g):
    """WR-110: a group of one item on the card's foot under another group's items is the list's add row, its foot."""
    if len(items) != 1 or abs(items[0]['y'] + items[0]['h'] - card['h']) > TOL:
        return False
    return any(i['y'] + i['h'] <= items[0]['y'] + TOL for k, v in groups.items() if k != g for i in v)


def judge_column(items, card, ink, found, sliver=0.0, foot=False):
    w, h = card['w'], card['h']
    items = sorted(items, key=lambda i: i['y'])
    beside = [p['x'] for p in card.get('plots') or [] if len(items) == 1]
    short = sizing.scaled(w) if len(items) == 1 else TOL
    for i in items:
        end = i['x'] + i['w']
        starts = i['x'] <= TOL or bounded(items, ink, 'left')
        ends = end >= w - short - sliver or any(near(end, x) for x in beside) or bounded(items, ink, 'right') or near(i['w'], w / 2)
        if not starts or not ends:
            found.append(f"WR-3 not edge to edge: {i['t']} spans {i['x']:.1f}..{i['x'] + i['w']:.1f} of {w:.1f}")
            break
    for a, b in zip(items, items[1:]):
        d = b['y'] - (a['y'] + a['h'])
        # A line of words between two rows (a day's name, a free hour) fills its place.
        said = any(k['t'] == 'TextBlock' and k['y'] >= a['y'] + a['h'] - TOL and k['y'] + k['h'] <= b['y'] + TOL for k in ink)
        if abs(d) > TOL and not (d > 0 and said):
            found.append(f"WR-2 {'gap' if d > 0 else 'overlap'} of {abs(d):.1f} between items at {a['y']:.1f} and {b['y']:.1f}")
            break
    first = items[0]
    if first['y'] > TOL and not foot:
        over = [k for k in ink if k['y'] + k['h'] <= first['y'] + TOL and k['x'] < first['x'] + first['w'] and k['x'] + k['w'] > first['x']]
        under = max((k['y'] + k['h'] for k in over), default=0.0)
        # Under a line of words or a picture the list keeps the family's small gap; over nothing it starts at the top.
        if first['y'] - under > (sizing.SMALL_INSET + PX if over else TOL):
            found.append(f"WR-1 space of {first['y'] - under:.1f} above the first item")
    # A list's rows are alike, its headings, its column titles and the lines between two rows (free time) each among themselves.
    for part in dict.fromkeys(i['t'] for i in items):
        sizes = [full_h(i) for i in items if i['t'] == part]
        if max(sizes) - min(sizes) > PX:
            found.append(f"WR-6 items unlike: {min(sizes):.1f}..{max(sizes):.1f}")
            break
    if len(items) > 1 or not card.get('plots'):
        optimal(items, found)
    cut(items, card, found)
    last = items[-1]
    if last['y'] + last['h'] > h + TOL:
        found.append(f"item past the card's foot ({last['y'] + last['h']:.1f} of {h:.1f})")


def bounded(items, others, side):
    """Whether something else of the card (words, a picture, another list) stands beside a list on this side: a list beside its picture,
    or one of two halves, runs to it as to the card's edge (the design's wide forms)."""
    # Under a title bar the two halves start at the bar, however low the list in one of them does.
    top = next((o['y'] + o['h'] for o in others if o['t'] == 'HeadView'), min(i['y'] for i in items))
    foot = max(i['y'] + i['h'] for i in items)
    level = [o for o in others if min(o['y'] + o['h'], foot) - max(o['y'], top) > 1]
    if side == 'left':
        return any(o['x'] + o['w'] <= items[0]['x'] + TOL for o in level)
    return any(o['x'] >= items[0]['x'] + items[0]['w'] - TOL for o in level)


def lined(items, card):
    """A list's items with the lines of words between its rows (a free hour) as wide as the rows they part: they stand on the rows'
    text edge, not in a column of their own."""
    rows = [i for i in items if i['t'] != 'TextBlock']
    if len(rows) == len(items) or not rows or any(not near(i['x'], rows[0]['x']) or not near(i['w'], rows[0]['w']) for i in rows):
        return items
    return [i if i['t'] != 'TextBlock' else dict(i, x=rows[0]['x'], w=rows[0]['w']) for i in items]


def judge_day(items, card, ink, found):
    """The blocks of a day on its hours: each as high as it lasts, the free time between them, so only their sides and cut are asked."""
    every = []
    judge_column(items, card, ink, every)
    found += [f for f in every if f.startswith('WR-3')]


def weeks(items):
    """The lines of a month's page, seven days each; none for any other grid."""
    lines = {}
    for i in items:
        lines.setdefault(round(i['y']), []).append(i)
    return [sorted(v, key=lambda i: i['x']) for _, v in sorted(lines.items())] if all(len(v) == WEEK for v in lines.values()) else []


def judge_month(lines, card, found):
    """A month's days are a scale, not a list's items: on the card's inset (after the week numbers, if any), each a seventh wide,
    line under line in the same columns, laid on whole pixels (one more or less to a day)."""
    inset = sizing.least_inset(card['w'], card['h'])[0]
    first, last = lines[0][0]['x'], max(i['x'] + i['w'] for i in lines[0])
    if first < inset - sizing.SMALL_INSET - PX or last > card['w'] - inset + sizing.SMALL_INSET + PX:
        found.append(f"a month's days inside the inset: {first:.1f}..{last:.1f} of {card['w']:.1f}")
    widths = [i['w'] for line in lines for i in line]
    if max(widths) - min(widths) > 2 * PX:
        found.append(f"a month's days unlike: {min(widths):.1f}..{max(widths):.1f} wide")
    if any(abs(i['x'] - o['x']) > PX for line in lines for i, o in zip(line, lines[0])):
        found.append("a month's weeks not in the same columns")
    for a, b in zip(lines, lines[1:]):
        if b[0]['y'] - (a[0]['y'] + a[0]['h']) < -2 * PX:
            found.append(f"a month's weeks over one another at {b[0]['y']:.1f}")
            break


def optimal(items, found):
    """WR-4 / WR-6 (2026-11-20): a family row is its optimal, its one fixed size: never stretched, never shrunk."""
    rows = [i for i in items if 'o' in i]
    if not rows:
        return
    for i in rows:
        if abs(full_h(i) - i['o']) > PX:
            found.append(f"WR-6 a row {full_h(i):.1f} tall is not its fixed size {i['o']:.1f}")
            break


def cut(items, card, found, axis='column'):
    """WR-4 (2026-11-20: "the last item will be cutoff to some extent then"): along the axis the items repeat, the last
    item may be cut (by the card or its list's viewport), and the first by a list scrolled to bring a later item into
    sight ("the cut item is part of the scroll view"); any other is a finding. A cut across that axis (a row of cells on
    a grid's last line cut by the card's foot) is the other axis' last item's, judged there."""
    def along(i):
        return (i.get('fh', i['h']) - i['h'] if axis == 'column' else i.get('fw', i['w']) - i['w']) > TOL
    for i in items[1:-1]:
        if i.get('cut') and along(i):
            found.append(f"an item other than the last is cut ({i['t']} at {i['x']:.0f},{i['y']:.0f})")
            break
    for i in items:
        share = sizing.sliver(i) if along(i) and sizing.draws(card, i) else None
        if share is not None:
            found.append(f"a sliver of an item: {share:.0%} of it shows ({i['t']} at {i['x']:.0f},{i['y']:.0f})")
            break


def judge_row(items, card, found, line=None, sliver=0.0):
    items = sorted(items, key=lambda i: i['x'])
    # WR-3 / WR-4: the first on the card's left edge; the last the right edge reaches is cut by it, fewer leave room.
    if items[0]['x'] > TOL:
        found.append(f"WR-3 not from the left edge{line or ''}: the first at {items[0]['x']:.1f}")
    for a, b in zip(items, items[1:]):
        d = b['x'] - (a['x'] + a['w'])
        if abs(d) > TOL:
            found.append(f"WR-2 {'gap' if d > 0 else 'overlap'} of {abs(d):.1f} between items{line or ''}")
            break
    # [S-22702] Items that share the card's width: what each draws is alike, the outer boxes run on to the card's edge.
    sizes = [i['dw'] if 'dw' in i else full_w(i) for i in items]
    if max(sizes) - min(sizes) > PX:
        found.append(f"WR-6 items unlike: {min(sizes):.1f}..{max(sizes):.1f} wide{line or ''}")
    cut(items, card, found, 'row')


def judge_grid(items, card, ink, found, sliver=(0.0, 0.0)):
    rows = {}
    for i in items:
        rows.setdefault(round(i['y']), []).append(i)
    lines = [sorted(v, key=lambda i: i['x']) for _, v in sorted(rows.items())]
    for n, line in enumerate(lines):
        judge_row(line, card, found, line=f' (line {n + 1})', sliver=sliver[0])
    heads = [line[0] | {'w': card['w'], 'x': 0.0, 'cut': line[0].get('cut') and line is lines[-1]} for line in lines]
    judge_column(heads, card, ink, found)


def merge_rows(groups):
    """Rows of items laid by panels of their own (a month's weeks) whose items stand in the same columns are one grid."""
    merged, used = {}, set()
    keys = sorted(groups)
    for k in keys:
        if k in used:
            continue
        items = list(groups[k])
        if axis_of(items) == 'row' and len(items) > 1:
            cols = [round(i['x']) for i in sorted(items, key=lambda i: i['x'])]
            for other in keys:
                if other != k and other not in used and axis_of(groups[other]) == 'row'                         and [round(i['x']) for i in sorted(groups[other], key=lambda i: i['x'])] == cols:
                    items.extend(groups[other])
                    used.add(other)
        used.add(k)
        merged[k] = items
    return merged


def sliver_of(card, kind):
    """A fence's icon boxes stand on the desktop icon grid from the body's top-left ([S-14501], "Desktop icons keep
    Windows' look"): past its icons the body is the desktop's empty grid, the sliver a box does not fill at the far edge
    and the foot and the boxes no icon stands in alike. What may stand empty past the last box across and down: for a
    fence the card's whole width and height, any other kind none."""
    if kind != 'fence':
        return (0.0, 0.0)
    return (card['w'], card['h'])


def judge(card, kind=None):
    # [S-18675] A card that shows the message base shows no items: the message's rules judge it, never the items'.
    if card.get('messages'):
        return [{'group': 'message', 'axis': '-', 'items': 0, 'findings': messages.judge(card)}]
    base, foot = picture_base(card)
    theirs = [id(i) for i in base_items(card, foot)] if foot is not None else []
    groups = {}
    for i in card.get('items', []):
        if id(i) in theirs or i is sizing.lone(card):
            continue
        groups.setdefault(i['g'], []).append(i)
    groups = merge_rows(groups)
    out = []
    if foot is not None:
        out.append({'group': 'picture', 'axis': '-', 'items': len(base_items(card, foot)), 'findings': judge_picture(card, base, foot)})
    for g, items in sorted(groups.items()):
        found = []
        items = lined(items, card)
        axis = axis_of(items)
        sliver = sliver_of(card, kind)
        # What stands over a group: the ink outside the items and the other groups' items (a list over its add row).
        over = card.get('ink', []) + [i for k, v in groups.items() if k != g for i in v]
        if kind in MONTHS and weeks(items):
            judge_month(weeks(items), card, found)
        elif kind in TIMED:
            judge_day(items, card, over, found)
        elif axis == 'column':
            judge_column(items, card, over, found, sliver=sliver[0], foot=footed(items, card, groups, g))
        elif axis == 'row':
            judge_row(items, card, found, sliver=sliver[0])
        else:
            judge_grid(items, card, over, found, sliver=sliver)
        out.append({'group': g, 'axis': axis, 'items': len(items), 'findings': found})
    hidden = [] if foot is not None else covered(card)
    if hidden:
        out.append({'group': 'marks', 'axis': '-', 'items': len(hidden), 'findings': hidden})
    return out


def picture_base(card):
    """[S-18720] The card's picture base and its foot item's room where an item shows, else (base or None, None)."""
    bases = card.get('pictureBase') or []
    if not bases:
        return None, None
    base = bases[0]
    return base, base.get('foot')


def inside(box, room, tol=TOL):
    return (box['x'] >= room['x'] - tol and box['y'] >= room['y'] - tol
            and box['x'] + box['w'] <= room['x'] + room['w'] + tol and box['y'] + box['h'] <= room['y'] + room['h'] + tol)


def overlaps(a, b):
    dx = min(a['x'] + a['w'], b['x'] + b['w']) - max(a['x'], b['x'])
    dy = min(a['y'] + a['h'], b['y'] + b['h']) - max(a['y'], b['y'])
    return dx > 1 and dy > 1


def base_items(card, foot):
    """The items in the base's foot room: its item (the dump's item boxes whose middle stands in the room)."""
    def middle_in(i):
        x, y = i['x'] + i['w'] / 2, i['y'] + i['h'] / 2
        return foot['x'] <= x <= foot['x'] + foot['w'] and foot['y'] <= y <= foot['y'] + foot['h']
    return [i for i in card.get('items', []) if middle_in(i)]


def judge_picture(card, base, foot):
    """[S-18720] The picture base's item on its card: at the foot, edge to edge, whole, its text in its room and in the card,
    nothing but the picture under its text (the chip or any other mark over it is a finding). The picture is the card's
    content: no WR-1 room over the item."""
    w, h = card['w'], card['h']
    found = []
    # The picture and the item's room together are the card's whole face; a picture short of an edge leaves room that is no
    # picture's, judged as any card's.
    pic = base.get('picture')
    if pic:
        left, top = min(pic['x'], foot['x']), min(pic['y'], foot['y'])
        right = max(pic['x'] + pic['w'], foot['x'] + foot['w'])
        bottom = max(pic['y'] + pic['h'], foot['y'] + foot['h'])
        if left > TOL or top > TOL or right < w - TOL or bottom < h - TOL:
            found.append(f"the picture stops short of the card's edges ({left:.1f},{top:.1f}..{right:.1f},{bottom:.1f} of {w:.1f} x {h:.1f})")
    items = base_items(card, foot)
    if not items:
        return ['the picture base shows its foot room with no item in it']
    for i in items:
        if i['x'] > TOL or i['x'] + i['w'] < w - TOL:
            found.append(f"WR-3 the picture's item is not edge to edge: {i['x']:.1f}..{i['x'] + i['w']:.1f} of {w:.1f}")
        if i.get('cut') or full_h(i) - i['h'] > TOL or full_w(i) - i['w'] > TOL:
            found.append(f"the picture's item is cut ({i['t']} at {i['x']:.0f},{i['y']:.0f})")
        bottom = i['y'] + i['h']
        if bottom < h - TOL:
            found.append(f"room of {h - bottom:.1f} between the picture's item and the card's foot")
        elif bottom > h + TOL:
            found.append(f"the picture's item past the card's foot ({bottom:.1f} of {h:.1f})")
    card_box = {'x': 0.0, 'y': 0.0, 'w': w, 'h': h}
    for text in card.get('texts', []):
        letters = text.get('ink', text)
        if not any(overlaps(letters, i) for i in items):
            continue
        if not inside(letters, card_box):
            found.append(f"the picture's item's text at {letters['x']:.0f},{letters['y']:.0f} stands outside the card")
            break
        if not inside(letters, foot):
            found.append(f"the picture's item's text at {letters['x']:.0f},{letters['y']:.0f} stands outside its room"
                         f"{' (the scrim)' if base.get('over') else ''}")
            break
    # Anything drawn outside the item that is not the picture (the chip's dot and words, a glyph, a ring) over its text.
    marks = [k for k in card.get('ink', []) if not k.get('pic')]
    if base.get('chip'):
        marks.append(dict(base['chip'], t='chip'))
    for m in marks:
        if any(overlaps(m, t.get('ink', t)) for t in card.get('texts', []) if any(overlaps(t.get('ink', t), i) for i in items)):
            found.append(f"a {m['t']} at {m['x']:.0f},{m['y']:.0f} stands over the picture's item's text")
            break
    return found


def covered(card):
    """A mark outside the items (a status glyph, a ring) standing over an item's text hides it. [S-14317] The text is its
    letters (`ink`: its box less its side bearings and its line's leading), where the dump has them: a reading placed by its
    ink at the room's end reaches into the status glyph's corner with its box alone (a stale UV index's "1", whose box ran
    10 past its letters under the glyph)."""
    marks = [k for k in card.get('ink', []) if k['t'] in ('FontIcon', 'ProgressRing', 'Image')]
    hidden = []
    for m in marks:
        for text in card.get('texts', []):
            t = text.get('ink', text)
            dx = min(m['x'] + m['w'], t['x'] + t['w']) - max(m['x'], t['x'])
            dy = min(m['y'] + m['h'], t['y'] + t['h']) - max(m['y'], t['y'])
            if dx > 1 and dy > 1:
                hidden.append(f"a {m['t']} at {m['x']:.0f},{m['y']:.0f} stands over an item's text")
                break
    return hidden


def check(kind, looks, drawn, out, sizes):
    """[S-14341] Judges a kind's renders, drawn once for every check (scripts/renders.py), linked into <out>/png;
    [S-14814] every state in its default style and every other style (`looks`: (state, style) pairs)."""
    results = []
    for state, style in looks:
        for n, size in enumerate(sizes):
            label = size if size in SIZES else f'set{n}'
            job = renders.Job(kind, state, size, style=style)
            png = os.path.join(out, 'png', f'{kind}.{job.label}.{label}.png')
            layout = png + '.layout.json'
            result = drawn[job]
            renders.place(result, png)
            row = {'kind': kind, 'state': job.label, 'sizes': size}
            if result.timed_out or not os.path.exists(layout):
                row['error'] = ' '.join(['render timed out' if result.timed_out else 'render failed', *result.output.splitlines()[-1:]])
                results.append(row)
                continue
            with open(layout, encoding='utf-8') as f:
                data = json.load(f)
            row['cards'] = [{'tier': c['tier'], 'w': c['w'], 'h': c['h'], 'cell': c['cell'], 'groups': judge(c, kind)} for c in data['cards']]
            results.append(row)
    return results


def self_test():
    """The judge's rules on made-up cards, each a case the owner's rules decide."""
    def row(y, h=30.0, o=30.0, w=300.0, **k):
        return dict({'t': 'RowBlock', 'g': 0, 'x': 0.0, 'y': y, 'w': w, 'h': h, 'o': o}, **k)

    def day(kind):
        blocks = [dict(row(0, h=60), t='Border'), dict(row(90), t='Border')]
        return not [f for g in judge(card(blocks), kind) for f in g['findings']]

    def col(x, w=60.0, **k):
        return dict({'t': 'Border', 'g': 0, 'x': x, 'y': 0.0, 'w': w, 'h': 100.0}, **k)

    def card(items, h=110.0):
        return {'w': 300.0, 'h': h, 'cell': 10.0, 'scale': 1, 'items': items, 'ink': [], 'texts': []}

    def findings(c):
        return [f for g in judge(c) for f in g['findings']]

    cases = [
        # Owner, 2026-11-20: "they should just keep their size and the last item will be cutoff to some extent then".
        ('rows of 30 in 110, the fourth cut after 20', card([row(0), row(30), row(60), row(90, h=20, fh=30, cut=True)]), True),
        ('a short list: two rows, the room under them empty', card([row(0), row(30)]), True),
        ('rows stretched to 36.7 to fill 110', card([row(0, h=36.67), row(36.67, h=36.67), row(73.33, h=36.67)]), False),
        ('rows squeezed under their 30', card([row(0, h=27.5), row(27.5, h=27.5), row(55, h=27.5), row(82.5, h=27.5)]), False),
        ('a list scrolled: the first row cut at its top, the last whole', card([row(0, h=20, fh=30, cut=True), row(20), row(50), row(80)]), True),
        ('a row in the middle cut', card([row(0), row(30, h=20, fh=30, cut=True), row(50)]), False),
        ('a space over the first row', card([row(10), row(40)]), False),
        # The redesign's lists: a line of free time between two rows, headings of their own height, a list beside its picture.
        ('a free hour between two rows', card([row(0), dict(row(30, h=20, o=20), t='TextBlock', x=86.0, w=48.0), row(50), row(80)]), True),
        ('a heading higher than the rows', card([dict(row(0, h=20, o=20), t='Grid'), row(20), row(50)]), True),
        ('rows of two heights', card([row(0), row(30, h=40, o=40), row(70)]), False),
        ('a list beside its picture', dict(card([row(0, w=180, x=120.0), row(30, w=180, x=120.0)]),
                                           ink=[{'t': 'Rectangle', 'x': 12.0, 'y': 12.0, 'w': 90.0, 'h': 60.0}]), True),
        ('a list short of the left edge, nothing beside it', card([row(0, w=180, x=120.0), row(30, w=180, x=120.0)]), False),
        ('a list 4 under its words', dict(card([row(40), row(70)]), ink=[{'t': 'TextBlock', 'x': 12.0, 'y': 12.0, 'w': 90.0, 'h': 24.0}]), True),
        ('a list 12 under its words', dict(card([row(48), row(78)]), ink=[{'t': 'TextBlock', 'x': 12.0, 'y': 12.0, 'w': 90.0, 'h': 24.0}]), False),
        ('a gap between rows', card([row(0), row(34)]), False),
        ('columns of 60 from the left edge, the last cut by the right edge',
         dict(card([col(x) for x in (0.0, 60.0, 120.0, 180.0, 240.0)] + [col(300.0, w=30.0, fw=60.0, cut=True)]), w=330.0), True),
        ('columns of 60 from the left edge, fewer than the width', card([col(x) for x in (0.0, 60.0, 120.0)]), True),
        ('a column in the middle cut', card([col(0.0), col(60.0, w=30.0, fw=60.0, cut=True), col(90.0)]), False),
        # [S-18646] A narrow card's grid: tiles of 110 one column wide, the room at the right the list's.
        ('tiles of 110 down a 300 card, room at the right',
         card([row(0, h=50, o=50, w=110, cell=True), row(50, h=50, o=50, w=110, cell=True)]), True),
        # [S-20604] An item alone in its card is the card: its size is the card's, whatever its natural.
        ('one item that is the whole card', card([row(0, h=110)]), True),
        ('one row of a list at another size than its own', card([row(0, h=50)]), False),
        ('a reading over its graph', dict(card([row(0, h=50)]), plots=[{'x': 0, 'y': 50, 'w': 300, 'h': 60}]), True),
        ('a reading beside its graph', dict(card([row(0, w=100, h=20)], h=20.0), plots=[{'x': 100, 'y': 0, 'w': 200, 'h': 20}]), True),
        ('a reading short of its graph', dict(card([row(0, w=80, h=20)], h=20.0), plots=[{'x': 100, 'y': 0, 'w': 200, 'h': 20}]), False),
        # [S-14810] A cut item shows a third of itself or is not drawn.
        ('rows of 30 in 94, 4 of the fourth', dict(card([row(0), row(30), row(60), row(90, h=4, fh=30, cut=True)], h=94.0),
                                                   ink=[{'t': 'Image', 'x': 12, 'y': 90, 'w': 16, 'h': 4}]), False),
        ('rows of 30 in 94, nothing drawn of the fourth', card([row(0), row(30), row(60), row(90, h=4, fh=30, cut=True)], h=94.0), True),
        ('rows of 160 down a 300 card (not cells)', card([row(0, w=160), row(30, w=160)]), False),
    ]
    failed = 0
    for name, c, ok in cases:
        got = findings(c)
        if (not got) != ok:
            failed += 1
            print(f'FAIL {name}: {got}')

    # [S-14317] The marks rule: a glyph over an item's text is a finding, judged by its letters where the dump has them.
    glyph = {'t': 'FontIcon', 'x': 302, 'y': 16, 'w': 16, 'h': 16}
    box = {'x': 268, 'y': 11, 'w': 50, 'h': 110}
    marks = [
        ('a glyph over a text box with no letters known', {'ink': [glyph], 'texts': [dict(box)]}, True),
        ('a glyph over the box of a reading beside its letters',
         {'ink': [glyph], 'texts': [dict(box, ink={'x': 280, 'y': 36, 'w': 22, 'h': 70})]}, False),
        ('a glyph over the letters', {'ink': [glyph], 'texts': [dict(box, ink={'x': 280, 'y': 20, 'w': 30, 'h': 70})]}, True),
    ]
    for name, c, finds in marks:
        if bool(covered(c)) != finds:
            failed += 1
            print(f'FAIL {name}')
    cases += marks
    # [S-18675] A state card: the message judged, no items expected of it.
    stated = card([])
    stated['messages'] = [{'form': 'stack', 'glyph': {'x': 134, 'y': 25, 'w': 32, 'h': 32},
                           'sentence': {'x': 100, 'y': 65, 'w': 100, 'h': 20}}]
    if findings(stated):
        failed += 1
        print(f'FAIL a state card with its message centred: {findings(stated)}')
    stated['messages'][0]['actionCut'] = True
    if not findings(stated):
        failed += 1
        print('FAIL a state card whose action is cut')
    # [S-18720] A picture base card: the item over the scrim at the foot, edge to edge, a chip at the top start.
    def pictured(over=True, item=None, chip=None, texts=None, ink=None, h=180.0):
        foot = {'x': 0.0, 'y': h - 30.0, 'w': 320.0, 'h': 30.0}
        picture = {'x': 0.0, 'y': 0.0, 'w': 320.0, 'h': h if over else h - 30.0}
        base = {'picture': picture, 'over': over, 'foot': foot}
        if chip:
            base['chip'] = chip
        item = item or {'t': 'ItemView', 'g': 0, 'x': 0.0, 'y': h - 30.0, 'w': 320.0, 'h': 30.0}
        text = {'t': 'TextBlock', 'x': 37.0, 'y': h - 22.0, 'w': 60.0, 'h': 14.0}
        return {'w': 320.0, 'h': h, 'cell': 10.0, 'scale': 1, 'items': [item],
                'ink': [dict(picture, t='Image', pic=True)] + (ink or []), 'texts': texts if texts is not None else [text],
                'pictureBase': [base], 'pictures': [picture]}

    chip = {'x': 8.0, 'y': 8.0, 'w': 96.0, 'h': 24.0}
    picture_cases = [
        ('a picture with its item over the scrim at the foot and a chip at the top', pictured(chip=chip), True),
        ('a picture with its item under it at the foot', pictured(over=False), True),
        ('a chip over the item\'s text', pictured(chip={'x': 8.0, 'y': 140.0, 'w': 96.0, 'h': 24.0}), False),
        ('a glyph over the item\'s text', pictured(ink=[{'t': 'FontIcon', 'x': 40.0, 'y': 160.0, 'w': 16.0, 'h': 16.0}]), False),
        ('the item\'s text outside the scrim', pictured(item={'t': 'ItemView', 'g': 0, 'x': 0.0, 'y': 140.0, 'w': 320.0, 'h': 40.0},
                                                       texts=[{'t': 'TextBlock', 'x': 37.0, 'y': 142.0, 'w': 60.0, 'h': 14.0}]), False),
        ('the item\'s text outside the card', pictured(texts=[{'t': 'TextBlock', 'x': 300.0, 'y': 158.0, 'w': 60.0, 'h': 14.0}]), False),
        ('room between the item and the foot', pictured(item={'t': 'ItemView', 'g': 0, 'x': 0.0, 'y': 146.0, 'w': 320.0, 'h': 30.0},
                                                         texts=[{'t': 'TextBlock', 'x': 37.0, 'y': 154.0, 'w': 60.0, 'h': 14.0}]), False),
        ('the item not edge to edge', pictured(item={'t': 'ItemView', 'g': 0, 'x': 8.0, 'y': 150.0, 'w': 304.0, 'h': 30.0}), False),
        ('the picture short of the card\'s top', dict(pictured(), pictureBase=[{'picture': {'x': 0.0, 'y': 20.0, 'w': 320.0, 'h': 160.0},
                                                                             'over': True, 'foot': {'x': 0.0, 'y': 150.0, 'w': 320.0, 'h': 30.0}}]), False),
        ('the item cut', pictured(item={'t': 'ItemView', 'g': 0, 'x': 0.0, 'y': 150.0, 'w': 320.0, 'h': 30.0, 'cut': True, 'fh': 60.0}), False),
    ]
    for name, c, ok in picture_cases:
        got = findings(c)
        if (not got) != ok:
            failed += 1
            print(f'FAIL {name}: {got}')
    cases += picture_cases
    if not day('calendarDay') or day('tasks'):
        failed += 1
        print('FAIL a day\'s blocks on its hours')
    def month(step=39.4, x=12.0, line=26.7):
        days = [{'t': 'Border', 'g': 0, 'x': x + d * step, 'y': 52 + w * line, 'w': step, 'h': 27.3} for w in range(5) for d in range(7)]
        return [f for g in judge({'w': 300.0, 'h': 230.0, 'items': days, 'ink': []}, 'calendar') for f in g['findings']]
    if month() or not month(x=2.0) or not month(line=20.0):
        failed += 1
        print('FAIL a month\'s days on the inset')
    parted = {'w': 200.0, 'h': 300.0, 'items': [row(0, w=200.0), row(60, w=200.0)], 'ink': [{'t': 'TextBlock', 'x': 12, 'y': 36, 'w': 60, 'h': 20, 'tx': 'Tomorrow'}]}
    if any(g['findings'] for g in judge(parted, 'calendar')) or not any(g['findings'] for g in judge(dict(parted, ink=[]), 'calendar')):
        failed += 1
        print('FAIL a day\'s name between two rows')
    count, bad = messages.self_test()
    failed += bad
    print(f'item-check self-test: {len(cases) + 4 + count - failed} of {len(cases) + 4 + count} passed')
    sys.exit(1 if failed else 0)


def main():
    if '--self-test' in sys.argv[1:]:
        self_test()
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    ap = argparse.ArgumentParser()
    renders.add_arguments(ap)
    ap.add_argument('--out', default=os.path.join(root, 'TestResults', 'item-check'))
    ap.add_argument('--sizes', help='size sets separated by ";" (default: the matrix, the steps round the natural, the range)')
    a = ap.parse_args()
    shared = renders.open_renders(a)
    kinds, _ = renders.pick(a, shared)
    os.makedirs(os.path.join(a.out, 'png'), exist_ok=True)
    sizes = a.sizes.split(';') if a.sizes else SIZES
    looks = shared.looks(kinds)
    drawn = shared.render([renders.Job(k, s, size, style=st) for k in kinds for s, st in looks[k] for size in sizes])
    results = []
    for k in kinds:
        results.extend(check(k, looks[k], drawn, a.out, sizes))
    with open(os.path.join(a.out, 'items.json'), 'w', encoding='utf-8') as f:
        json.dump(results, f, indent=1)
    lines, total, kinds_hit = [], 0, set()
    for r in results:
        if 'error' in r:
            lines.append(f"| {r['kind']} | {r['state']} | {r['sizes']} | - | - | {r['error']} |")
            total += 1
            kinds_hit.add(r['kind'])
            continue
        for c in r['cards']:
            for g in c['groups']:
                for finding in g['findings']:
                    lines.append(f"| {r['kind']} | {r['state']} | {c['tier']} {c['w']:.0f}x{c['h']:.0f} | {g['group']} | {g['axis']} | {finding} |")
                    total += 1
                    kinds_hit.add(r['kind'])
    with open(os.path.join(a.out, 'items.md'), 'w', encoding='utf-8') as f:
        f.write('| kind | state | card | group | axis | finding |\n|---|---|---|---|---|---|\n')
        f.write('\n'.join(lines) + '\n')
    print(f'item-check: {total} findings in {len(kinds_hit)} of {len(kinds)} kinds'
          f' ({shared.drawn} renders drawn in {shared.seconds:.0f} s, the rest from the cache)')
    for line in lines[:200]:
        print(' ', line)
    renders.swept(a)
    sys.exit(1 if total else 0)


if __name__ == '__main__':
    main()
