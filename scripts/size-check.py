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
import sys

import numpy as np
from PIL import Image

import ink as inks
import pngdiff
import renders
import sizing
from cardfacts import (FAULT, INK, LARGE, WARNING, Look, add_look_arguments, box_of, cell, finding, foot, glyphs, holds, middle_in,
                       name, overlap, panels, parts, plan_of, render, right, shown, table as rows_of, texts, whole, words)

STUB = 5
SHRINK = 0.8
NEARLY = 0.95
CRUMB = 4.0  # DIP
GLYPH_MARGIN = 1 / 8  # of its size


def said(card):
    """Everything the card's texts say, as one string: whether a word of a smaller card is in it still."""
    return ' '.join(' '.join(words(t['tx'])) for t in texts(card) if not t['mark'])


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

def check(look, reference, out):
    """One look's findings and its large boxes' empty share."""
    row, results, cards = look.row, list(look.failures), look.cards
    natural = next((c for c in cards if c['tier'] == 'natural'), None)
    says = natural is None or bool(texts(natural))
    empty = []
    ground = look.theme.endswith('-transparent')
    for card, image, ink, scale in zip(cards, look.pixels, look.ink, look.scales):
        found = judge(card, says, float(ink.mean()), inks.bands_of(ink, scale), bare=ground)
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
            results.extend(dict(row, box=box_of(card), **f) for f in against(image, f"{row['kind']}.{look.label}.{look.theme}.png", out, reference))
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


def table(results, empty):
    lines = rows_of(results)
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
    add_look_arguments(ap)
    ap.add_argument('--out', default=os.path.join(root, 'TestResults', 'size-check'))
    ap.add_argument('--reference', help="a folder of natural boxes to hold these against (another run's <out>/natural)")
    a = ap.parse_args()
    shared = renders.open_renders(a, a.theme)
    kinds, _ = renders.pick(a, shared)
    plan = plan_of(a, shared, kinds)
    results_of = render(plan, shared, a.ground)
    results, empty, cards = [], [], 0
    for kind, look, sets in plan:
        found, room, count = check(Look(kind, look, sets, shared, results_of, a.ground, a.out), a.reference, a.out)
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
