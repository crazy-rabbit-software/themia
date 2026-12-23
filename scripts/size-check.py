"""[S-20606] The size check: a widget kind in every style and state at every size, for the faults a person finds by looking at
its matrix sheet (docs/WIDGET-KIT.md 17.4, docs/WIDGET-RULES.md WR-156..WR-158). Needs a Debug build of the app.

usage: python scripts/size-check.py --exe <Themia.exe> [--changed [range] | --kinds a,b | --all] [--styles s1,s2]
                                    [--states s1,s2 | --states all] [--sizes 60x60,30x400 | --sizes matrix] [--theme dark|light]
                                    [--ground transparent] [--out <dir>] [--reference <dir>] [--jobs 2] [--timeout 120]

It draws each look (every style in the kind's first state, every other state in the default style; `--styles`, `--states` pick)
at the 21 boxes of the size matrix, and each style's first state at a walk of boxes between them too, through the one render
pass the checks share (scripts/renders.py: cached by build, at most four render processes on the PC, a hard timeout a
picture). It judges the render's own facts (`--layout-json`: every text and glyph with its words, the size it is drawn at, its
letters' box, what is hidden of it, the letters left before its ellipsis; items, plots, pictures, fields, marks, messages) and
the picture's pixels where the facts do not say. `--ground transparent` draws the Transparent card, whose content runs to the
card's edges by design: its cuts are judged, not its insets or ink on the edge. The rules, each finding naming kind, style,
state, theme, box and the value:

- `blank` (a): no ink in the card; or an ellipsis or a button as the only thing; as a warning, no word or figure in a box of
  80 x 30 or more where the natural size has some.
- `cut` (b): letters or a glyph hidden at the card's edge, a clip or a slot too small for them; a text wider than its room and
  not cut with an ellipsis (a word broken where the text wraps); an action cut; a problem mark over a text; two texts over one
  another; a cut item of which less than a third shows, or of what it holds under 4 DIP; ink that runs into the card's
  edge or its rounded corner. The last item of a list cut by the card is the owner's rule (WR-4), never a finding.
- `inset` (c): letters or a glyph nearer to an edge than the inset of a side that long (scripts/sizing.py). Not asked of what
  runs edge to edge by design, known by the facts and never by a kind's name: a text over a picture, a plot's own labels, a
  free field, a repeated item, a column's head, a problem mark, a message.
- `small` (d): a text under 9 DIP or a glyph under 12, as drawn with every scale round it (a warning within a twentieth of it).
- `stub` (e): a text cut to fewer than 5 letters.
- `growth` (f): a box wider and taller than another that lacks a text, a plot or a picture the smaller shows, or cuts a text
  the smaller shows whole; as warnings, one that lacks a glyph, shows fewer whole items, or draws its largest text more than
  a fifth smaller, and one that lacks a text of the smaller's own form (not in the natural size, or a headline where the larger
  shows a list or a month).
- `empty` (g): a list, never a finding: the share of 10 DIP cells with no ink in the large boxes. A list's fixed rows
  rightly leave room (WR-5).
- `natural` (h): with `--reference <dir>`, the natural box against `<dir>/<kind>.<look>.<theme>.png`, pixel by pixel
  (scripts/pngdiff.py). Every run writes its own natural boxes to `<out>/natural`, so a run on the build before is the reference.

Writes <out>/sizes.json (every finding, every large box's empty share), <out>/sizes.md (one table to hand to a builder: one row a
fault with its boxes) and links the pictures into <out>/png. Exits 1 on a fault (a warning alone passes).
"""
import argparse
import json
import os
import re
import sys

import numpy as np
from PIL import Image

import ink as inks
import pngdiff
import renders
import sizing

# The boxes between the matrix's: squares, and widths and heights where forms change. Packed into pages by `pages`.
WALK = [(w, w) for w in (30, 50, 70, 80, 90, 100, 130, 160, 200, 300, 600)] \
    + [(w, 20) for w in (60, 120, 300)] + [(w, 30) for w in (60, 160, 300)] \
    + [(w, 60) for w in (80, 100, 130, 200, 240, 300, 400)] + [(w, 100) for w in (80, 130, 160, 200, 240, 400, 600)] \
    + [(20, 40), (20, 200), (40, 80), (40, 160), (60, 100), (60, 300), (110, 40), (110, 80), (110, 160), (160, 240), (200, 400),
       (300, 110), (240, 80), (240, 160), (240, 240), (240, 400), (400, 200), (600, 400)]
LARGE = {(800, 800), (800, 200), (200, 800), (30, 400), (600, 20)}
PAGE = (1560, 2600)  # DIP: a sheet that wraps, and the most of it that comes back at the raster scale (4096 px)
STUB = 5
SHRINK = 0.8
NEARLY = 0.95
CRUMB = 4.0  # DIP
GLYPH_MARGIN = 1 / 8  # of its size
INK = 60  # R, G and B summed: a pixel this far off another is another
FAULT, WARNING = 'fault', 'warning'


def finding(rule, what, value='', level=FAULT):
    """`what` names the fault without its numbers, so the same fault in several boxes is one row; `value` measures it here."""
    return {'rule': rule, 'level': level, 'what': what, 'value': value}


# ---- the facts of one card

def right(b):
    return b['x'] + b['w']


def foot(b):
    return b['y'] + b['h']


def overlap(a, b):
    """How far two boxes overlap, across and down (negative: apart)."""
    return (min(right(a), right(b)) - max(a['x'], b['x']), min(foot(a), foot(b)) - max(a['y'], b['y']))


def holds(outer, inner, tol=1.0):
    return (inner['x'] >= outer['x'] - tol and inner['y'] >= outer['y'] - tol
            and right(inner) <= right(outer) + tol and foot(inner) <= foot(outer) + tol)


def middle_in(outer, inner):
    x, y = inner['x'] + inner['w'] / 2, inner['y'] + inner['h'] / 2
    return outer['x'] <= x <= right(outer) and outer['y'] <= y <= foot(outer)


def parts(card):
    """Every text and glyph of the card, in and outside its items, once (a font icon is dumped with the text block that draws
    it), each with its letters' box as `box`, whether it is one of the card's problem marks, and the item it stands in."""
    out = []
    for p in card.get('ink', []) + card.get('texts', []):
        if p['t'] != 'TextBlock' or not (p.get('gl') or (p.get('tx') or '').strip()):
            continue
        box = p.get('ink', p)
        mark = 'gl' in p and any(middle_in(m, p) or middle_in(p, m) for m in card.get('marks', []))
        within = [i for i in card.get('items', []) if middle_in(i, p)]
        out.append(dict(p, box=box, mark=mark, item=min(within, key=lambda i: i['w'] * i['h']) if within else None))
    return out


def texts(card):
    return [p for p in parts(card) if 'tx' in p]


def glyphs(card):
    return [p for p in parts(card) if 'gl' in p]


def whole(p):
    """Whether a text says all it has to: not cut, by an ellipsis or by an edge."""
    return 'kept' not in p and 'need' not in p and max(p.get('hid', [0])) <= 1


def name(p):
    if 'gl' in p:
        return f"glyph {p['gl']}"
    return f'"{p["tx"].strip()}"'


def shown(p):
    return f'"{p["tx"][:p["kept"]]}..."' if 'kept' in p else name(p)


def words(text):
    """A text's words and figures, without case and signs: "10:42 AM" says 10, 42 and am, however a form lays them."""
    return tuple(re.findall(r'\w+', text.casefold()))


def said(card):
    """Everything the card's texts say, as one string: whether a word of a smaller card is in it still."""
    return ' '.join(' '.join(words(t['tx'])) for t in texts(card) if not t['mark'])


def panels(card):
    """The items that repeat, by the panel that lays them."""
    out = {}
    for i in sizing.repeated(card):
        out.setdefault(i['g'], []).append(i)
    return {g: items for g, items in out.items() if len(items) > 1}


# ---- the rules on one card

def judge(card, natural_says=True, ink=None, bands=None, bare=False):
    """The findings of one card by its facts, and by what was measured on the picture: `ink`, the share of its pixels with
    ink, and `bands`, the empty bands round it. `bare`: the Transparent card, which keeps no inset."""
    found = blank(card, natural_says, ink)
    if any(f['what'] == 'nothing drawn' for f in found):
        return found
    return found + cuts(card) + ([] if bare else insets(card, bands)) + small(card) + stubs(card)


def blank(card, natural_says=True, ink=None):
    drawn = parts(card)
    full = any(card.get(k) for k in ('plots', 'pictures', 'fields'))
    if ink is not None and ink <= 0 or ink is None and not drawn and not full and not card.get('items') and not card.get('ink'):
        return [finding('blank', 'nothing drawn')]
    if full:
        return []
    written = [t for t in texts(card) if not t['mark']]
    legible = [t for t in written if t.get('kept', 1) > 0]
    icons = [g for g in glyphs(card) if not g['mark']]
    buttons = [b for b in card.get('ink', []) if b['t'] == 'Button']
    if written and not legible and not icons:
        return [finding('blank', 'an ellipsis is the only thing', name(written[0]))]
    if buttons and not card.get('items') and all(any(holds(b, p) for b in buttons) for p in written + icons):
        return [finding('blank', 'a button is the only thing', ', '.join(name(p) for p in written + icons))]
    if not legible and natural_says and card['w'] >= 80 and card['h'] >= 30:
        return [finding('blank', 'no word or figure', ', '.join(name(g) for g in icons), WARNING)]
    return []


SIDES = ('left', 'top', 'right', 'foot')


def cuts(card):
    found = []
    drawn = parts(card)
    rows = [i for i in card.get('items', []) if i.get('cut') and i is not sizing.lone(card)]
    for p in drawn:
        # What a list's cut item loses with it is the list's (WR-4), on the axis the item is cut; a field scrolls its text.
        row = next((i for i in rows if middle_in(i, p) or holds(i, p)), None)
        spared = [False] * 4
        if row is not None:
            across, down = row.get('fw', row['w']) - row['w'] > sizing.TOL, row.get('fh', row['h']) - row['h'] > sizing.TOL
            spared = [across, down, across, down]
        if any(middle_in(f, p) for f in card.get('fields', [])):
            spared = [spared[0], True, spared[2], True]
        # A glyph's box has a margin round what it draws.
        least = max(1, GLYPH_MARGIN * p['fs']) if 'gl' in p else 1
        hidden = [(SIDES[n], h) for n, h in enumerate(p.get('hid', [])) if h > least and not spared[n]]
        what = 'the problem mark' if p['mark'] else name(p)
        if hidden:
            found.append(finding('cut', f'{what} cut flat', ', '.join(f'{h:.1f} at its {side}' for side, h in hidden)))
        elif 'need' in p and not (row is not None and spared[0]):
            needs, room = p['need']
            found.append(finding('cut', f'{what} wider than its room, no ellipsis', f'{needs:.0f} in {room:.0f}'))
    for m in card.get('messages', []) or []:
        if m.get('actionCut'):
            found.append(finding('cut', "the message's action cut", f"{m.get('action', {}).get('w', 0):.0f} wide"))
    letters = [t for t in drawn if 'tx' in t and not t['mark']]
    for mark in card.get('marks', []):
        over = next((t for t in drawn if not t['mark'] and min(overlap(mark, t['box'])) > 1), None)
        if over is not None:
            found.append(finding('cut', 'the problem mark over the content', f"over {name(over)}"))
    for n, a in enumerate(letters):
        b = next((b for b in letters[n + 1:] if min(overlap(a['box'], b['box'])) > 2), None)
        if b is not None:
            found.append(finding('cut', 'two texts over one another', f'{name(a)} and {name(b)}'))
            break
    return found


def centred(low, high):
    """Whether what stands between two bands is in the middle of the axis."""
    return abs(low - high) <= max(2.0, 0.1 * (low + high))


def insets(card, bands=None):
    """Letters and glyphs inside the inset, by their boxes; `bands`: the empty bands (left, top, right, foot) round the
    card's ink on the picture, which also see what the facts have no box for (an arc, a picture in an item)."""
    w, h = card['w'], card['h']
    free = (card.get('pictures') or []) + (card.get('fields') or []) + (card.get('heads') or []) \
        + (card.get('messages') or []) + sizing.repeated(card)
    # A graph behind its reading leaves the reading its inset: only what stands in no item is the plot's own label.
    judged = [p for p in parts(card) if not p['mark'] and not any(middle_in(f, p) for f in free)
              and (p['item'] is not None or not any(middle_in(f, p) for f in card.get('plots') or []))]
    if not judged:
        return []
    # A single item that is not the whole card (a reading over its graph) keeps the inset of its own box.
    own = judged[0]['item'] if all(p['item'] is not None and p['item'] is judged[0]['item'] for p in judged) else None
    long, tall = (own['w'], own['h']) if own is not None else (w, h)
    room = own if own is not None else {'x': 0.0, 'y': 0.0, 'w': w, 'h': h}
    letters = (min(p['box']['x'] for p in judged) - room['x'], min(p['box']['y'] for p in judged) - room['y'],
               right(room) - max(right(p['box']) for p in judged), foot(room) - max(foot(p['box']) for p in judged))
    seen = bands if bands is not None and not free and not card.get('plots') and not card.get('marks') else letters
    left, top, end, under = (min(a, b) for a, b in zip(letters, seen))
    # A few parts in the middle of the card take the centred inset (FormNeed.Centred), a tenth of the side.
    few = len(judged) <= 3
    across = min(sizing.inset_at(long), sizing.centred_inset_at(long) if few and centred(left, end) else sizing.INSET)
    down = min(sizing.inset_at(tall), sizing.centred_inset_at(tall) if few and centred(top, under) else sizing.INSET)
    found = []
    for n, (band, inset) in enumerate(((left, across), (top, down), (end, across), (under, down))):
        what = 'content' if letters[n] < band + 1 else 'a drawing'
        if band < inset - max(0.75, sizing.slack(inset, 2.0)):
            found.append(finding('inset', f'{what} inside the inset at the {SIDES[n]}', f'{max(0, band):.1f} of {inset:.1f}'))
    return found


def small(card):
    """The smallest text under the least and the smallest glyph, one finding each: the value names it and counts the others."""
    found = []
    for what, drawn, least in (('text', texts(card), sizing.LEAST_TEXT), ('glyph', glyphs(card), sizing.LEAST_GLYPH)):
        under = sorted((p for p in drawn if p['fs'] < least - 0.1), key=lambda p: p['fs'])
        if not under:
            continue
        # A few hundredths under is a form measured a little short, not one too small to read.
        level = FAULT if under[0]['fs'] < NEARLY * least else WARNING
        others = f' and {len(under) - 1} more' if len(under) > 1 else ''
        found.append(finding('small', f'{what} under {least:.0f}', f"{under[0]['fs']:.1f} {name(under[0])}{others}", level))
    return found


def stubs(card):
    # The same name cut in ten cells of a month is one finding.
    return list({t['tx']: finding('stub', f'{name(t)} cut to a stub', shown(t)) for t in texts(card)
                 if t.get('kept', STUB) < min(STUB, len(t['tx'].strip()))}.values())


# ---- one look over its sizes

def growth(cards):
    """What a box loses against a smaller one that fits in it, both axes. Each loss is named once a box, with the largest
    smaller box that shows it."""
    found = []
    facts = [facts_of(c) for c in cards]
    natural = next((said(c) for c in cards if c['tier'] == 'natural'), None)
    order = sorted(range(len(cards)), key=lambda n: -cards[n]['w'] * cards[n]['h'])
    for n, big in enumerate(cards):
        if big.get('messages'):
            continue
        b, seen = facts[n], set()
        for m in order:
            little = cards[m]
            if m == n or little['w'] > big['w'] + 0.1 or little['h'] > big['h'] + 0.1 or little.get('messages') \
                    or (little['w'] >= big['w'] - 0.1 and little['h'] >= big['h'] - 0.1):
                continue
            for key, value, level in lost(facts[m], b, natural):
                if key not in seen:
                    seen.add(key)
                    found.append((n, finding('growth', key, f"{value + '; ' if value else ''}at {box_of(little)}", level)))
    return found


def facts_of(card):
    rows = [i for items in panels(card).values() for i in items]
    single = [t for t in texts(card) if not t['mark'] and not any(middle_in(r, t) for r in rows)]
    return {
        'texts': single,
        'whole': [t for t in single if whole(t)],
        'said': said(card),
        'cut': {words(t['tx']) for t in texts(card) if not whole(t)},
        'uncut': {words(t['tx']) for t in texts(card) if whole(t)},
        'glyphs': {g['gl'] for g in glyphs(card) if not g['mark'] and not any(middle_in(r, g) for r in rows)},
        'every glyph': {g['gl'] for g in glyphs(card)},
        'plot': bool(card.get('plots')),
        'picture': bool(card.get('pictures')),
        'items': max((sum(not i.get('cut') for i in items) for items in panels(card).values()), default=0),
        'value': max((t.get('fx', t['fs']) for t in single), default=0),
    }


def lost(a, b, natural=None):
    """What the smaller box `a` shows and the larger `b` does not, as (what, value, level). A text the natural size does not
    say either (`natural`, its words) is a small form's own (a count for a list, figures for a clock's face), and so is a
    headline a list or a month takes the place of: a warning."""
    headline = a['items'] == 0 and b['items'] > 0
    for t in a['whole']:
        key = words(t['tx'])
        if any(word not in b['said'] for word in key):
            own = natural is not None and any(word not in natural for word in key)
            yield f'loses {name(t)}', '', WARNING if own or headline else FAULT
        elif key in b['cut'] and key not in b['uncut']:
            yield f'cuts {name(t)}, whole in a smaller box', '', FAULT
    for thing in ('plot', 'picture'):
        if a[thing] and not b[thing]:
            yield f'loses the {thing}', '', FAULT
    if headline:
        return
    for g in sorted(a['glyphs'] - b['every glyph']):
        yield f'loses glyph {g}', '', WARNING
    if b['items'] < a['items']:
        yield 'shows fewer whole items', f"{b['items']}, {a['items']}", WARNING
    if a['value'] and b['value'] and b['value'] < SHRINK * a['value']:
        yield 'draws its largest text smaller', f"{b['value']:.0f}, {a['value']:.0f}", WARNING


# ---- the pixels

def slivers(card, ink, scale):
    """A cut item of which too little shows: less than a third of it, or only the first pixels of its icon or letters (under
    CRUMB DIP of ink at the card's foot; its box may show more than a third, its padding does). One whose part in the card
    draws nothing is none."""
    for i in card.get('items', []):
        if not i.get('cut') or i['y'] <= sizing.TOL:
            continue
        shown = ink[int(i['y'] * scale):int(foot(i) * scale), max(0, int(i['x'] * scale)):int(right(i) * scale)]
        rows = np.nonzero(shown.any(axis=1))[0]
        if len(rows) == 0:
            continue
        share = sizing.sliver(i)
        if share is not None:
            return finding('cut', 'a sliver of the next item', f'{share:.0%} of it shows')
        left = foot(i) - i['y'] - rows[0] / scale
        if i.get('fh', i['h']) - i['h'] > sizing.TOL and left < CRUMB:
            return finding('cut', 'a sliver of the next item', f'{left:.1f} DIP of what it shows')
    return None


def filled(ink, scale, cell=10.0):
    """The share of the card's 10 DIP cells with ink."""
    h, w = ink.shape
    rows, cols = max(1, round(h / scale / cell)), max(1, round(w / scale / cell))
    ys, xs = np.linspace(0, h, rows + 1).astype(int), np.linspace(0, w, cols + 1).astype(int)
    held = sum(ink[ys[r]:ys[r + 1], xs[c]:xs[c + 1]].any() for r in range(rows) for c in range(cols))
    return held / (rows * cols)


def drawn(card, pixels, scale):
    """The card without the texts and glyphs of which the picture shows nothing: one laid in a slot too narrow for its first
    letter and an ellipsis is in the facts and draws neither."""
    def shows(p):
        if p['t'] != 'TextBlock':
            return True
        box = p.get('ink', p)
        at = pixels[max(0, int(box['y'] * scale)):int(np.ceil(foot(box) * scale)), max(0, int(box['x'] * scale)):int(np.ceil(right(box) * scale))]
        return at.size > 0 and int((at.max(axis=(0, 1)).astype(int) - at.min(axis=(0, 1)).astype(int)).sum()) > INK + 30

    return dict(card, ink=[p for p in card.get('ink', []) if shows(p)], texts=[p for p in card.get('texts', []) if shows(p)])


def measured(card, ink, scale):
    """The card with its texts' and glyphs' letters as the picture has them: the facts take a text's side bearings from its
    first look alone, which is off by some DIP in a large text of several looks or lines. Where the picture shows more than the
    text there (a plot, a picture, another text over its box), the facts stand."""
    if card.get('plots') or card.get('pictures'):
        return card
    every = card.get('ink', []) + card.get('texts', [])
    return dict(card, ink=[letters(p, every, ink, scale) for p in card.get('ink', [])],
                texts=[letters(p, every, ink, scale) for p in card.get('texts', [])])


def letters(p, every, ink, scale):
    if p['t'] != 'TextBlock' or any(o is not p and o['t'] != 'Button' and min(overlap(o, p)) > 0.5
                                    and not (o['t'] == 'FontIcon' and holds(o, p) and holds(p, o)) for o in every):
        return p
    x0, y0 = max(0, int(p['x'] * scale)), max(0, int(p['y'] * scale))
    ys, xs = np.nonzero(ink[y0:int(np.ceil(foot(p) * scale)), x0:int(np.ceil(right(p) * scale))])
    if len(xs) == 0:
        return p
    box = {'x': (x0 + xs.min()) / scale, 'y': (y0 + ys.min()) / scale,
           'w': (xs.max() + 1 - xs.min()) / scale, 'h': (ys.max() + 1 - ys.min()) / scale}
    out = dict(p, ink=box)
    if 'hid' in p:
        # Cut only where its ink runs to the end of what it is seen through.
        see = p['see']
        room = (box['x'] - see['x'], box['y'] - see['y'], right(see) - right(box), foot(see) - foot(box))
        out['hid'] = [h if at < 1.5 else 0 for h, at in zip(p['hid'], room)]
    return out


def edge_ink(pixels, card, scale):
    """Ink on the card's edge: the ring of pixels right inside its outline, along its sides and round its corners, off the
    card's colour there. What runs edge to edge by design is left out: plots, pictures, fields, messages and a list's items."""
    line = int(np.ceil(scale))  # the card's outline
    rings = inks.depth(inks.shape_of(pixels), line + 2)
    ring = rings == line + 1
    mask = ring & inks.off_ground(pixels, INK)
    for free in (card.get('plots') or []) + (card.get('pictures') or []) + (card.get('fields') or []) \
            + [i for i in card.get('items') or [] if i is not sizing.lone(card)] + [i for i in card.get('ink', []) if i['t'] == 'Image']:
        y0, x0 = int(free['y'] * scale) - 1, int(free['x'] * scale) - 1
        mask[max(0, y0):int(np.ceil(foot(free) * scale)) + 1, max(0, x0):int(np.ceil(right(free) * scale)) + 1] = False
    count = int(mask.sum())
    if count < 4:
        return None
    ys, xs = np.nonzero(mask)
    x, y = xs.mean() / scale, ys.mean() / scale
    side = min((x, 'left'), (y, 'top'), (card['w'] - x, 'right'), (card['h'] - y, 'foot'))[1]
    return finding('cut', f'ink on the card\'s edge at the {side}', f'{count / scale:.0f} DIP of it, round {x:.0f},{y:.0f}')


# ---- the run

def box_of(card):
    return f"{card['w']:.0f}x{card['h']:.0f}"


def pages(boxes, natural):
    """The walk's boxes as sheets of `--sizes wrap,..`, by height so their rows are filled, none taller than PAGE; the
    natural is the matrix's."""
    out, sheet, x, over = [], [], 0.0, 0.0  # over: the rows above the one being filled
    last = 0
    for w, h in sorted(set(boxes) - {natural}, key=lambda b: (b[1], b[0])):
        wide = max(w, 110) + 24  # its label's room, and the gap
        if x + wide > PAGE[0]:
            x, over = 0.0, over + last + 46
        if sheet and over + h + 46 > PAGE[1]:
            out.append(sheet)
            sheet, x, over = [], 0.0, 0.0
        sheet.append(f'{w}x{h}')
        x, last = x + wide, h  # by height: the row is as tall as its last box
    return [','.join(['wrap', *s]) for s in out + [sheet] if s]


def looks_of(shared, kind, styles, states):
    """The (state, style) pairs to draw: those the checks share, or every style and state asked for."""
    entry = next(k for k in shared.catalog() if k['id'] == kind)
    offered, names = entry['states'] or [''], entry['styles'] or ['']
    for asked, there, what in ((styles, names, 'style'), ([s for s in states or [] if s != 'all'], offered, 'state')):
        wrong = [s for s in asked or [] if s not in there]
        if wrong:
            sys.exit(f"{kind} has no {what} {', '.join(wrong)} (has: {', '.join(there)})")
    if not styles and not states:
        return shared.looks([kind])[kind]
    chosen = offered if states and 'all' in states else states or offered[:1]
    # The default style is asked for by no name, as the shared looks do, so its pictures are the other checks' too.
    return [(state, '' if style == names[0] else style) for style in styles or names for state in chosen]


def job_of(kind, state, sizes, style, ground):
    flags = renders.Job.flags + (('--background', ground) if ground else ())
    return renders.Job(kind, state, sizes, flags, style)


def check(kind, look, sets, shared, results_of, ground, out, reference):
    """One look's findings and its large boxes' empty share."""
    state, style = look
    entry = next(k for k in shared.catalog() if k['id'] == kind)
    theme = f'{shared.theme}-{ground}' if ground else shared.theme
    row = {'kind': kind, 'style': style or (entry['styles'] or ['-'])[0], 'state': state or 'default', 'theme': theme}
    label = renders.Job(kind, state, style=style).label
    cards, pixels, scales, results = [], [], [], []
    for n, sizes in enumerate(sets):
        result = results_of[job_of(kind, state, sizes, style, ground)]
        png = os.path.join(out, 'png', f'{kind}.{label}.{theme}.{n}.png')
        renders.place(result, png)
        if not result.drawn or not result.laid_out:
            said = [line.split('failed:', 1)[1].strip() for line in result.output.splitlines() if 'failed:' in line]
            why = ' '.join(['timed out' if result.timed_out else 'failed', *said[-1:]])
            results.append(dict(row, box=sizes[:40], **finding('render', f'the render {why}', result.crashed)))
            continue
        with open(result.layout, encoding='utf-8') as f:
            layout = json.load(f)
        picture = pngdiff.load(result.png)
        scale = sizing.raster(picture.shape[1], layout)
        for card in layout['cards']:
            cards.append(card)
            pixels.append(inks.crop(picture, card, scale))
            scales.append(scale)
    natural = next((c for c in cards if c['tier'] == 'natural'), None)
    says = natural is None or bool(texts(natural))
    empty = []
    drawn_ink = [inks.ink_of(image, scale) for image, scale in zip(pixels, scales)]
    cards = [measured(drawn(card, image, scale), ink, scale) for card, image, ink, scale in zip(cards, pixels, drawn_ink, scales)]
    for card, image, ink, scale in zip(cards, pixels, drawn_ink, scales):
        found = judge(card, says, float(ink.mean()), inks.bands_of(ink, scale), bare=bool(ground))
        next_item = slivers(card, ink, scale)
        if next_item is not None:
            found.append(next_item)
        edge = None if ground else edge_ink(image, card, scale)
        # What the facts already name as cut, or as inside the inset at that side, is not told twice.
        if edge is not None and not any('cut flat' in f['what'] or f['rule'] == 'inset' and f['what'][-4:] == edge['what'][-4:] for f in found):
            found.append(edge)
        results.extend(dict(row, box=box_of(card), **f) for f in found)
        if (round(card['w']), round(card['h'])) in LARGE:
            empty.append(dict(row, box=box_of(card), empty=round(1 - filled(ink, scale), 2)))
        if card['tier'] == 'natural' and natural is not None:
            results.extend(dict(row, box=box_of(card), **f) for f in against(image, f'{kind}.{label}.{theme}.png', out, reference))
    results.extend(dict(row, box=box_of(cards[n]), **f) for n, f in growth(cards))
    return results, empty, len(cards)


def against(image, file, out, reference):
    """The natural box kept in <out>/natural and, with a reference folder, held against the same file there."""
    folder = os.path.join(out, 'natural')
    os.makedirs(folder, exist_ok=True)
    Image.fromarray(image.astype(np.uint8)).save(os.path.join(folder, file))
    if not reference:
        return []
    path = os.path.join(reference, file)
    if not os.path.exists(path):
        return [finding('natural', 'no reference picture', file, WARNING)]
    before = pngdiff.load(path)
    if before.shape != image.shape:
        return [finding('natural', 'another size than the reference', f'{image.shape[1]}x{image.shape[0]}, {before.shape[1]}x{before.shape[0]} px')]
    # A level or two of antialiasing differs from one render to the next: only a pixel plainly off counts.
    moved = pngdiff.changed(before, image) & (np.abs(before - image).sum(axis=2) > INK)
    if not moved.any():
        return []
    return [finding('natural', 'differs from the reference', f'{int(moved.sum())} px in {pngdiff.bbox(moved)}')]


def grouped(results):
    """The findings as the table shows them: one row a fault of a look, with every box it stands in and its values."""
    rows = {}
    for r in results:
        key = (r['level'] != FAULT, r['kind'], r['style'], r['state'], r['theme'], r['rule'], r['what'])
        rows.setdefault(key, []).append((r['box'], r['value']))
    return [(key, at) for key, at in sorted(rows.items(), key=lambda i: i[0])]


def table(results, empty):
    def cell(text):
        return str(text).replace('|', '\\|').replace('\n', ' ')

    lines = ['| level | kind | style | state | theme | rule | what | boxes (value) |', '|---|---|---|---|---|---|---|---|']
    for (warning, kind, style, state, theme, rule, what), at in grouped(results):
        boxes = '; '.join(f'{box} ({value})' if value else box for box, value in at)
        lines.append('| ' + ' | '.join(cell(c) for c in (WARNING if warning else FAULT, kind, style, state, theme, rule, what, boxes)) + ' |')
    if empty:
        boxes = [f'{w}x{h}' for w, h in sorted(LARGE)]
        lines += ['', 'Empty share of the large boxes (a list, not findings):', '',
                  '| kind | style | state | theme | ' + ' | '.join(boxes) + ' |', '|---|---|---|---|' + '---|' * len(boxes)]
        looks = {}
        for e in empty:
            looks.setdefault((e['kind'], e['style'], e['state'], e['theme']), {})[e['box']] = f"{e['empty']:.0%}"
        lines += ['| ' + ' | '.join([*map(cell, look), *(at.get(b, '-') for b in boxes)]) + ' |' for look, at in looks.items()]
    return '\n'.join(lines) + '\n'


def main():
    root = renders.repo_root()
    ap = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    renders.add_arguments(ap)
    ap.add_argument('--styles', help='these styles only, a,b (default: every style)')
    ap.add_argument('--states', help='these states only, a,b, in every style picked; "all": every state in every style')
    ap.add_argument('--sizes', help='these boxes only: WxH,.. or matrix (default: the matrix, and the walk for a first state)')
    ap.add_argument('--theme', choices=['dark', 'light'], default='dark')
    ap.add_argument('--ground', choices=['transparent'], help='on the Transparent card instead of the card with its ground')
    ap.add_argument('--out', default=os.path.join(root, 'TestResults', 'size-check'))
    ap.add_argument('--reference', help="a folder of natural boxes to hold these against (another run's <out>/natural)")
    a = ap.parse_args()
    shared = renders.open_renders(a, a.theme)
    kinds, _ = renders.pick(a, shared)
    split = lambda text: [s for s in text.split(',') if s] if text else None
    plan = []
    for kind in kinds:
        first = shared.states([kind])[kind][0]
        for look in looks_of(shared, kind, split(a.styles), split(a.states)):
            walk = pages(WALK, shared.natural(kind, look[1])) if look[0] == first else []
            plan.append((kind, look, [a.sizes] if a.sizes else ['matrix', *walk]))
    results_of = shared.render([job_of(kind, state, sizes, style, a.ground) for kind, (state, style), sets in plan for sizes in sets])
    results, empty, cards = [], [], 0
    for kind, look, sets in plan:
        found, room, count = check(kind, look, sets, shared, results_of, a.ground, a.out, a.reference)
        results += found
        empty += room
        cards += count
    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, 'sizes.json'), 'w', encoding='utf-8') as f:
        json.dump({'findings': results, 'empty': empty}, f, indent=1, ensure_ascii=False)
    text = table(results, empty)
    with open(os.path.join(a.out, 'sizes.md'), 'w', encoding='utf-8') as f:
        f.write(text)
    faults = [r for r in results if r['level'] == FAULT]
    sys.stdout.reconfigure(encoding='utf-8')
    print(f'size-check: {len(faults)} faults and {len(results) - len(faults)} warnings in {len({r["kind"] for r in results})} of {len(kinds)}'
          f' kinds, {cards} cards of {len(plan)} looks ({shared.drawn} pages drawn in {shared.seconds:.0f} s, the rest from the cache)')
    print(text if len(text) < 20000 else f'the table: {os.path.join(a.out, "sizes.md")}')
    sys.exit(1 if faults else 0)


if __name__ == '__main__':
    main()
