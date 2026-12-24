"""[S-20606] What the checks that judge a kind at every size share (scripts/size-check.py, scripts/design-check.py): the looks and
the walk of boxes they draw, one look's cards read from the render's facts and measured on its picture, a card's texts,
glyphs and repeated items, and a finding with its table. One way to read a card, whoever judges it.
"""
import json
import os
import re
import sys

import numpy as np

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
INK = 60  # R, G and B summed: a pixel this far off another is another
FAINT = 24  # and off it by the least shade a button's ground has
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


def panels(card):
    """The items that repeat, by the panel that lays them."""
    out = {}
    for i in sizing.repeated(card):
        out.setdefault(i['g'], []).append(i)
    return {g: items for g, items in out.items() if len(items) > 1}


DRAWN = ('Path', 'Polyline', 'Polygon', 'Line')


def graphs(card):
    """The card's graphs, which run edge to edge by design (D6): the plots its frame marks, and the lines and areas drawn over one
    another on one box (a meter's curve, its fill, its grid) of 28 wide and 6 high or more."""
    out = list(card.get('plots') or [])
    lines = [i for i in card.get('ink', []) if i['t'] in DRAWN and i['w'] >= 28 and i['h'] >= 6]
    for i in lines:
        if any(o is not i and holds(o, i) and holds(i, o) for o in lines) and not any(holds(g, i) for g in out):
            out.append({k: i[k] for k in 'xywh'})
    return out


# ---- the pixels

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
    offered, names = shared.states([kind])[kind], entry['styles'] or ['']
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


def add_look_arguments(ap):
    """The options that pick what is drawn of a kind, beside the renders' own (renders.add_arguments)."""
    ap.add_argument('--styles', help='these styles only, a,b (default: every style)')
    ap.add_argument('--states', help='these states only, a,b, in every style picked; "all": every state in every style')
    ap.add_argument('--sizes', help='these boxes only: WxH,.. or matrix (default: the matrix, and the walk for a first state)')
    ap.add_argument('--theme', choices=['dark', 'light'], default='dark')
    ap.add_argument('--ground', choices=['transparent'], help='on the Transparent card instead of the card with its ground')


def plan_of(a, shared, kinds):
    """What to draw, as (kind, (state, style), its size sets)."""
    split = lambda text: [s for s in text.split(',') if s] if text else None
    plan = []
    for kind in kinds:
        first = shared.states([kind])[kind][0]
        for look in looks_of(shared, kind, split(a.styles), split(a.states)):
            walk = pages(WALK, shared.natural(kind, look[1])) if look[0] == first else []
            plan.append((kind, look, [a.sizes] if a.sizes else ['matrix', *walk]))
    return plan


def render(plan, shared, ground):
    """Every picture of the plan, drawn now where the cache has none."""
    return shared.render([job_of(kind, state, sizes, style, ground) for kind, (state, style), sets in plan for sizes in sets])


class Look:
    """One look (a kind in a state, a style and a theme) as drawn: its cards at every box, each with its letters as the picture has
    them (`cards`), its pixels, their scale and their ink (`faint`: with
    grounds a shade off the card's, a button's or a cover's place); `failures`: the pictures that did not come."""

    def __init__(self, kind, look, sets, shared, results_of, ground, out):
        state, style = look
        entry = next(k for k in shared.catalog() if k['id'] == kind)
        self.theme = f'{shared.theme}-{ground}' if ground else shared.theme
        self.row = {'kind': kind, 'style': style or (entry['styles'] or ['-'])[0], 'state': state or 'default', 'theme': self.theme}
        self.label = renders.Job(kind, state, style=style).label
        self.pixels, self.scales, self.failures = [], [], []
        cards = []
        for n, sizes in enumerate(sets):
            result = results_of[job_of(kind, state, sizes, style, ground)]
            renders.place(result, os.path.join(out, 'png', f'{kind}.{self.label}.{self.theme}.{n}.png'))
            if not result.drawn or not result.laid_out:
                said = [line.split('failed:', 1)[1].strip() for line in result.output.splitlines() if 'failed:' in line]
                why = ' '.join(['timed out' if result.timed_out else 'failed', *said[-1:]])
                self.failures.append(dict(self.row, box=sizes[:40], **finding('render', f'the render {why}', result.crashed)))
                continue
            with open(result.layout, encoding='utf-8') as f:
                layout = json.load(f)
            picture = pngdiff.load(result.png)
            scale = sizing.raster(picture.shape[1], layout)
            for card in layout['cards']:
                cards.append(card)
                self.pixels.append(inks.crop(picture, card, scale))
                self.scales.append(scale)
        self.ink = [inks.ink_of(image, scale) for image, scale in zip(self.pixels, self.scales)]
        self.faint = [inks.ink_of(image, scale, FAINT) for image, scale in zip(self.pixels, self.scales)]
        self.cards = [measured(drawn(card, image, scale), ink, scale)
                      for card, image, ink, scale in zip(cards, self.pixels, self.ink, self.scales)]


def grouped(results):
    """The findings as the table shows them: one row a fault of a look, with every box it stands in and its values."""
    rows = {}
    for r in results:
        key = (r['level'] != FAULT, r['kind'], r['style'], r['state'], r['theme'], r['rule'], r['what'])
        rows.setdefault(key, []).append((r['box'], r['value']))
    return [(key, at) for key, at in sorted(rows.items(), key=lambda i: i[0])]


def cell(text):
    return str(text).replace('|', '\\|').replace('\n', ' ')


def table(results):
    """The findings as one table, one row a fault of a look with its boxes."""
    lines = ['| level | kind | style | state | theme | rule | what | boxes (value) |', '|---|---|---|---|---|---|---|---|']
    for (warning, kind, style, state, theme, rule, what), at in grouped(results):
        boxes = '; '.join(f'{box} ({value})' if value else box for box, value in at)
        lines.append('| ' + ' | '.join(cell(c) for c in (WARNING if warning else FAULT, kind, style, state, theme, rule, what, boxes)) + ' |')
    return lines
