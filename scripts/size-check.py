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

- `blank` (a): no ink in the card; or an ellipsis or, from 50 x 50 and unless the natural size is so too, a button as the only thing; as a warning, no word or figure in a box of
  80 x 30 or more where the natural size has some.
- `cut` (b): letters or a glyph hidden at the card's edge, a clip or a slot too small for them; a text wider than its room and
  not cut with an ellipsis (a word broken where the text wraps); an action cut; a problem mark over a text; two texts over one
  another; a cut item of which less than a third shows, or of what it holds under 4 DIP and which is not faded; ink the facts name that runs into the
  card's edge or its rounded corner (ink they have no box for is listed, no finding). The last item of a list cut by the card is the owner's rule (WR-4), never a finding.
- `inset` (c): letters, a glyph or a shape nearer to an edge than the design lets a box of this size have it
  (`sizing.least_inset`: 12 across from 100 wide, 4 in a small box or one line, 2 under 50; 4 down, 2 under 50 high). Not asked of
  what runs edge to edge by design, known by the facts and never by a kind's name: a graph (a marked plot, or the lines drawn over
  one another on one box) with its own labels, a bar on the foot, a text over a picture, a free field, a repeated item, a column's
  head, a problem mark, a message.
- `small` (d): a text under 9 DIP or a glyph under 12, as drawn with every scale round it (a warning within a twentieth of it).
- `stub` (e): a text cut to fewer than 5 letters.
- `sign`: a space before the percent or the degree sign ("18%", "9°"; the checks draw in English).
- `growth` (f): a box wider and taller than another that lacks a fact, a plot or a picture the smaller shows, or cuts a text of up to
  32 letters the smaller shows whole. A fact is what a text says, not how (scripts/wordings.py): a longer wording of the same stem and
  a figure rounded less are the same fact, another fact in its place is a loss. As warnings: a text said in fewer
  words (a lower rung of the same line), a glyph lost with no
  word in its place, fewer whole items, the largest text more than a fifth smaller, a small form's own words (not in the natural
  size, or a headline where the larger shows a list or a month), a drawing the facts do not describe where a smaller box has words.
  A message is held against the smaller boxes' message alone: a mark alone where one of them has words is a fault, fewer words a
  warning. Where the title bar arrives (the smallest box with one that holds the smaller) the body pays its height once: one rung
  shorter there is no finding. In music's least forms the cover and the title are one fact, what is playing.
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
import wordings
from cardfacts import (FAULT, INK, LARGE, WARNING, Look, add_look_arguments, box_of, cell, finding, foot, glyphs, graphs, holds, middle_in,
                       name, overlap, panels, parts, plan_of, render, right, shown, table as rows_of, texts, whole, words)

STUB = 5
SHRINK = 0.8
NEARLY = 0.95
CRUMB = 4.0  # DIP
DOT = 10  # DIP: a dot this small on a curve is the curve's
BAR = 6  # DIP: a bar this low may lie on the card's foot
GLYPH_MARGIN = 1 / 8  # of its size


# ---- the rules on one card

def judge(card, natural_says=True, ink=None, bands=None, bare=False, natural_button=False):
    """The findings of one card by its facts, and by what was measured on the picture: `ink`, the share of its pixels
    with ink, and `bands`, the empty bands round it. `bare`: the Transparent card, which
    keeps no inset. `natural_button`: the natural size shows buttons alone too, as the user set it."""
    found = blank(card, natural_says, ink, natural_button)
    if any(f['what'] == 'nothing drawn' for f in found):
        return found
    return found + cuts(card) + ([] if bare else insets(card, bands)) + small(card) + stubs(card) + signs(card)


def blank(card, natural_says=True, ink=None, natural_button=False):
    drawn = parts(card)
    full = any(card.get(k) for k in ('plots', 'pictures', 'fields'))
    if ink is not None and ink <= 0 or ink is None and not drawn and not full and not card.get('items') and not card.get('ink'):
        return [finding('blank', 'nothing drawn')]
    if full:
        return []
    written = [t for t in texts(card) if not t['mark']]
    legible = [t for t in written if t.get('kept', 1) > 0]
    icons = [g for g in glyphs(card) if not g['mark']]
    if written and not legible and not icons:
        return [finding('blank', 'an ellipsis is the only thing', name(written[0]))]
    # The least form of what has no figure is its button (D3 d), and a widget set to its buttons alone shows them at every size.
    if buttons_alone(card) and not natural_button and min(card['w'], card['h']) >= 50:
        return [finding('blank', 'a button is the only thing', ', '.join(name(p) for p in written + icons))]
    if not legible and natural_says and card['w'] >= 80 and card['h'] >= 30:
        return [finding('blank', 'no word or figure', ', '.join(name(g) for g in icons), WARNING)]
    return []


def buttons_alone(card):
    """Whether every word and glyph of a card stands in its buttons."""
    buttons = [b for b in card.get('ink', []) if b['t'] == 'Button']
    drawn = [p for p in parts(card) if not p['mark']]
    return bool(buttons) and not card.get('items') and all(any(holds(b, p) for b in buttons) for p in drawn)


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


def insets(card, bands=None):
    """Letters, glyphs and shapes nearer to an edge than the design lets a box of this size have them (sizing.least_inset). What runs
    edge to edge by design is known by the facts: a graph (its frame's plot or its drawn lines, cardfacts.graphs), what spans the card,
    a bar on its foot. A shape's box may be wider than what it paints: it is as near as the picture's own ink (`bands`, measured). A
    drawing the facts have no box for is no finding: the run lists it (`untold`)."""
    w, h = card['w'], card['h']
    free = (card.get('pictures') or []) + (card.get('fields') or []) + (card.get('heads') or []) \
        + (card.get('messages') or []) + sizing.repeated(card)
    plots = graphs(card)
    # A graph behind its reading leaves the reading its inset: only what stands in no item is the plot's own label.
    strip = min(w, h) < 50  # a glyph's round button fills a box this small from edge to edge (the finals' 20 high boxes)
    judged = [p for p in parts(card) if not p['mark'] and not ('gl' in p and strip) and not any(middle_in(f, p) for f in free)
              and (p['item'] is not None or not any(middle_in(f, p) for f in plots))]
    # What stands on a scale's line that runs from side to side (hours of rain) is the graph's, as wide as its hour.
    axes = [i for i in card.get('ink', []) if i['t'] == 'Rectangle' and i['h'] <= 1.1 and i['w'] >= w - 1]
    drawn = [i for i in shapes(card) if not any(middle_in(f, i) for f in free + plots)
             and not any(abs(foot(i) - a['y']) <= 1 for a in axes)] if judged else []
    if not judged:
        return []
    # A single item that is not the whole card (a reading over its graph) keeps the inset of its own box.
    own = judged[0]['item'] if all(p['item'] is not None and p['item'] is judged[0]['item'] for p in judged) else None
    room = own if own is not None else {'x': 0.0, 'y': 0.0, 'w': w, 'h': h}
    across, down = sizing.least_inset(room['w'], room['h'])
    found = []
    for what, boxes in (('content', [p['box'] for p in judged]), ('a drawing', drawn)):
        if not boxes:
            continue
        near = (min(b['x'] for b in boxes) - room['x'], min(b['y'] for b in boxes) - room['y'],
                 right(room) - max(right(b) for b in boxes), foot(room) - max(foot(b) for b in boxes))
        if what == 'a drawing' and bands:
            near = [max(a, b) for a, b in zip(near, bands)]
        for n, (band, inset) in enumerate(zip(near, (across, down, across, down))):
            if band < inset - sizing.allowance(inset):
                found.append(finding('inset', f'{what} inside the inset at the {SIDES[n]}', f'{max(0, band):.1f} of {inset:.0f}'))
    return found


def shapes(card):
    """The filled shapes and images the facts name (a track, a dial, a cover) that keep an inset: not one that spans the card
    (a ground, a hairline) nor a bar laid on its foot, nor a dot no text stands beside, which marks a place on a curve."""
    w, h = card['w'], card['h']
    lines = [p['box'] for p in parts(card) if 'tx' in p]
    marks = lambda i: i['t'] == 'Ellipse' and i['w'] <= DOT and not any(min(foot(i), foot(t)) - max(i['y'], t['y']) > 1 for t in lines)
    return [i for i in card.get('ink', []) if i['t'] in ('Rectangle', 'Ellipse', 'Image', 'ProgressRing')
            and i['w'] < w - 1 and i['h'] < h - 1 and not (foot(i) >= h - 1 and i['h'] <= BAR) and not marks(i)]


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


def signs(card):
    """A figure set apart from its sign, which English writes together; a degree with its scale ("9 °C") is not judged."""
    wrong = {name(t) for t in texts(card) if re.search(r'\d\s+(?:%|°(?!\s?[CF]\b))', t['tx'])}
    return [finding('sign', 'a space before the sign', ', '.join(sorted(wrong)))] if wrong else []


# ---- one look over its sizes

def holds_box(big, little):
    """Whether a box is as wide and as high as another and larger than it."""
    return little['w'] <= big['w'] + 0.1 and little['h'] <= big['h'] + 0.1 \
        and (little['w'] < big['w'] - 0.1 or little['h'] < big['h'] - 0.1)


def arrives(little, big, cards):
    """Whether the title bar arrives from one box to the other: `big` is the smallest box with a bar that holds the bar-less `little`."""
    return not little.get('head') and bool(big.get('head')) \
        and not any(c.get('head') and holds_box(big, c) and holds_box(c, little) for c in cards)


def message_growth(cards):
    """What a message says less than in a smaller box, each box held against the smaller one that says the most: its words gone, or
    fewer words. Where the title bar arrives it may be one rung shorter, a rung being a wording one of the boxes says."""
    title = next((c['head']['tx'] for c in cards if (c.get('head') or {}).get('tx')), '')
    said = [plain_of(c, title) for c in cards]
    rungs = sorted({s for s in said if s}, key=len)
    found = []
    for n, big in enumerate(cards):
        if said[n] is None:
            continue
        worst = None
        for m, little in enumerate(cards):
            if not said[m] or not holds_box(big, little) or len(said[m]) <= len(said[n]):
                continue
            by = rungs.index(said[m]) - (rungs.index(said[n]) if said[n] else -1)
            if said[n] and by <= 1 and arrives(little, big, cards):
                continue
            if worst is None or len(said[m]) > len(said[worst]):
                worst = m
        if worst is not None:
            what, level = ('the message says it in fewer words', WARNING) if said[n] else ('a mark alone where a smaller box says it in words', FAULT)
            found.append((n, finding('growth', what, f'"{said[n]}", "{said[worst]}" at {box_of(cards[worst])}', level)))
    return found


def plain_of(card, title=''):
    """What the card's message says, without the name a bar-less card puts before it ("Mixer: No output device"), '' for a mark alone; None for a card without one, or whose message says something no part shows."""
    messages = card.get('messages') or []
    if not messages:
        return None
    says = ' '.join(m['says'].strip() for m in messages if m.get('says') and 'sentence' in m)
    return says.removeprefix(f'{title}:').strip() if title else says


def least_form(card):
    """Whether music's card is one of its least forms: one line, or too narrow for the names under the cover ([S-21082], [S-21092])."""
    return card['h'] < 60 or card['w'] < 90


def playing(little, big, a, b, what):
    """Whether what music's larger box lacks of a least form is the cover where it says the title, or the title where it shows the
    cover: each says what is playing ([S-21092])."""
    if not least_form(little):
        return False
    if what == 'loses the picture':
        return not a['texts'] and any(re.search(r'[^\W\d_]{2}', t['tx']) for t in b['texts'])
    first = max(a['texts'], key=lambda t: (round(t['fs']), -t['y']), default=None)
    return first is not None and what == f'loses {name(first)}' and not a['picture'] and b['picture'] and least_form(big)


def growth(cards, kind=None):
    """What a box loses against a smaller one that fits in it, both axes. Each loss is named once a box, with the largest
    smaller box that shows it."""
    found = []
    facts = [facts_of(c) for c in cards]
    natural = next((f['said'] for c, f in zip(cards, facts) if c['tier'] == 'natural'), None)
    title = next((c['head']['tx'] for c in cards if (c.get('head') or {}).get('tx')), '')
    order = sorted(range(len(cards)), key=lambda n: -cards[n]['w'] * cards[n]['h'])
    for n, big in enumerate(cards):
        if big.get('messages'):
            continue
        b, seen, told = facts[n], set(), []
        for m in order:
            little = cards[m]
            if little.get('messages') or not holds_box(big, little):
                continue
            step = arrives(little, big, cards)
            for key, value, level in lost(facts[m], b, natural, title):
                # The bar's height is paid once: a lower rung of a line there is no finding.
                if step and key.endswith('in fewer words') or kind == 'music' and playing(little, big, facts[m], b, key):
                    continue
                # One fact is lost once, however many ways the smaller boxes write it ("in 18m", "18m").
                fact = re.fullmatch(r'loses "(.*)"', key, re.DOTALL)
                if key not in seen and not (fact and told and not wordings.Said(told).missing(fact[1])):
                    seen.add(key)
                    told += [fact[1]] if fact else []
                    found.append((n, finding('growth', key, f"{value + '; ' if value else ''}at {box_of(little)}", level)))
    return found


def phrased(single):
    """The words under a figure said with it ("charge" under "78%", "EU" under "25"), by the words' text."""
    figures = [t for t in single if re.fullmatch(r'[\d.,]+\s?\S{0,3}', t['tx'].strip())]
    under = lambda f, t: abs(t['y'] - foot(f)) <= 4 and (abs(t['x'] - f['x']) <= 2 or abs(right(t) - right(f)) <= 2)
    return {t['tx']: f"{f['tx']} {t['tx']}" for t in single for f in figures if t is not f and not re.search(r'\d', t['tx']) and under(f, t)}


def facts_of(card):
    rows = [i for items in panels(card).values() for i in items]
    single = [t for t in texts(card) if not t['mark'] and not any(middle_in(r, t) for r in rows)]
    scale = wordings.ticks(single)
    return {
        'texts': single,
        'whole': [t for t in single if whole(t) and t not in scale],
        'said': wordings.Said([t['tx'] for t in texts(card) if not t['mark']] + list(phrased(single).values())),
        'phrases': phrased(single),
        'cut': {words(t['tx']) for t in texts(card) if not whole(t) and not with_its_item(card, t)},
        # The facts do not say when a text of several lines ends in an ellipsis: only one line proves its words shown.
        'line': {words(t['tx']) for t in texts(card) if whole(t) and t['h'] < 2 * t['fs']},
        'uncut': {words(t['tx']) for t in texts(card) if whole(t)},
        'glyphs': {g['gl'] for g in glyphs(card) if not g['mark'] and not any(middle_in(r, g) for r in rows)},
        'every glyph': {g['gl'] for g in glyphs(card)},
        'undescribed': not parts(card) and not any(card.get(k) for k in ('ink', 'pictures', 'plots', 'fields')),
        'plot': bool(graphs(card)),
        'picture': bool(card.get('pictures')),
        'items': max((sum(not i.get('cut') for i in items) for items in panels(card).values()), default=0),
        'value': max((t.get('fx', t['fs']) for t in single), default=0),
    }


def with_its_item(card, t):
    """Whether what is hidden of a text is what the card's edge cuts of its list's last item (WR-4)."""
    return 'kept' not in t and 'need' not in t and any(i.get('cut') and middle_in(i, t) for i in sizing.repeated(card))


def lost(a, b, natural=None, title=''):
    """What the smaller box `a` shows and the larger `b` does not, as (what, value, level): by what is said, not by how
    (scripts/wordings.py). A text the natural size does not say either (`natural`) is a small form's own (a count for a list,
    figures for a clock's face), and so is a headline a list or a month takes the place of: a warning. The widget's name (`title`)
    is its subject, no fact: a sentence that says a word of it ("Air is fair") has it, one that leaves it out altogether warns."""
    if b['undescribed'] and a['whole']:
        # A dial says the time without a word; the facts name no drawing of its own hand, so what it says cannot be read here.
        yield 'a drawing the facts do not describe where a smaller box has words', name(a['whole'][0]), WARNING
        return
    subject = {t[1] for t in wordings.tokens(title) if t[0] == 'word'}
    headline = a['items'] == 0 and b['items'] > 0
    for t in a['whole']:
        key = words(t['tx'])
        gone = b['said'].missing(t['tx'])
        if gone and subject.issuperset(gone):
            if not subject & b['said'].words:
                yield 'does not say its name', name(t), WARNING
        elif gone:
            own = natural is not None and bool(natural.missing(t['tx']))
            if b['said'].shorter(a['phrases'].get(t['tx'], t['tx'])):
                if not own:
                    yield f'says {name(t)} in fewer words', '', WARNING
                continue
            if own or headline:
                yield "leaves out a small form's own words", name(t), WARNING
            else:
                yield f'loses {name(t)}', '', FAULT
        elif key in b['cut'] and key not in b['uncut'] and key in a['line'] and len(t['tx'].strip()) <= wordings.HELD:
            yield f'cuts {name(t)}, whole in a smaller box', '', FAULT
    for thing in ('plot', 'picture'):
        if a[thing] and not b[thing]:
            yield f'loses the {thing}', '', FAULT
    if headline:
        return
    # A glyph alone is the least box's (D3 d); where the larger one says it in words nothing is lost.
    for g in sorted(a['glyphs'] - b['every glyph']) if not b['texts'] else []:
        yield f'loses glyph {g}', '', WARNING
    if b['items'] < a['items']:
        yield 'shows fewer whole items', f"{b['items']}, {a['items']}", WARNING
    if a['value'] and b['value'] and b['value'] < SHRINK * a['value']:
        yield 'draws its largest text smaller', f"{b['value']:.0f}, {a['value']:.0f}", WARNING


# ---- the pixels

def slivers(card, ink, scale):
    """A cut item of which too little shows: less than a third of it, or only the first pixels of its icon or letters (under
    CRUMB DIP of ink at the card's foot; its box may show more than a third, its padding does), unless it is faded there, as the
    lists fade what the edge cuts ([S-21608]). One whose part in the card draws nothing is none."""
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
        if i.get('fh', i['h']) - i['h'] > sizing.TOL and left < CRUMB and i.get('op', 1) >= 1:
            return finding('cut', 'a sliver of the next item', f'{left:.1f} DIP of what it shows')
    return None


def filled(ink, scale, cell=10.0):
    """The share of the card's 10 DIP cells with ink."""
    h, w = ink.shape
    rows, cols = max(1, round(h / scale / cell)), max(1, round(w / scale / cell))
    ys, xs = np.linspace(0, h, rows + 1).astype(int), np.linspace(0, w, cols + 1).astype(int)
    held = sum(ink[ys[r]:ys[r + 1], xs[c]:xs[c + 1]].any() for r in range(rows) for c in range(cols))
    return held / (rows * cols)


def edge_ink(edge, card, scale):
    """Ink on the card's edge (`edge`: inks.edge_of), and whether the facts name what draws it: (finding, True), or what the run lists
    (its words, False), or None. What runs edge to edge by design is left out: graphs, pictures, fields, messages, a list's items, what
    spans the card, a bar on its foot."""
    mask = edge.copy()
    spans = [i for i in card.get('ink', []) if i['t'] == 'Image' or i['t'] in ('Rectangle', 'Ellipse')
             and (i['w'] >= card['w'] - 1 or i['h'] >= card['h'] - 1 or foot(i) >= card['h'] - 1 and i['h'] <= BAR)]
    for free in graphs(card) + (card.get('pictures') or []) + (card.get('fields') or []) \
            + [i for i in card.get('items') or [] if i is not sizing.lone(card)] + spans:
        y0, x0 = int(free['y'] * scale) - 1, int(free['x'] * scale) - 1
        mask[max(0, y0):int(np.ceil(foot(free) * scale)) + 1, max(0, x0):int(np.ceil(right(free) * scale)) + 1] = False
    strip = min(card['w'], card['h']) < 50
    ys, xs = np.nonzero(mask)
    xs, ys = xs / scale, ys / scale
    told, inside = np.zeros(len(xs), bool), np.zeros(len(xs), bool)
    on = lambda b, by: (xs >= b['x'] - by) & (xs <= right(b) + by) & (ys >= b['y'] - by) & (ys <= foot(b) + by)
    for p in parts(card):
        b = p['box']
        whole = b['x'] >= 0.5 and b['y'] >= 0.5 and right(b) <= card['w'] - 0.5 and foot(b) <= card['h'] - 0.5
        # Letters that end inside the card are not cut however near its line they stand (their inset is `insets`'), nor is the round
        # button that fills a one-line box.
        if 'tx' in p and whole or 'gl' in p and strip:
            inside |= on(p, 3 if 'gl' in p else 1)
        else:
            told |= on(b, 1)
    for i in shapes(card):
        told |= on(i, 1)
    for which, named in ((told & ~inside, True), (~told & ~inside, False)):
        count = int(which.sum())
        if count < 4:
            continue
        x, y = xs[which].mean(), ys[which].mean()
        side = min((x, 'left'), (y, 'top'), (card['w'] - x, 'right'), (card['h'] - y, 'foot'))[1]
        value = f'{count / scale:.0f} DIP of it, round {x:.0f},{y:.0f}'
        return (finding('cut', f'ink on the card\'s edge at the {side}', value), True) if named else (f'{side}: {value}', False)
    return None


# ---- the run

def check(look, reference, out):
    """One look's findings, its large boxes' empty share, and the drawings on a card's edge the facts have no box for."""
    row, results, cards = look.row, list(look.failures), look.cards
    natural = next((c for c in cards if c['tier'] == 'natural'), None)
    says = natural is None or bool(texts(natural))
    empty, untold = [], []
    button = natural is not None and buttons_alone(natural)
    ground = look.theme.endswith('-transparent')
    for card, image, ink, scale in zip(cards, look.pixels, look.ink, look.scales):
        found = judge(card, says, float(ink.mean()), inks.bands_of(ink, scale), bare=ground, natural_button=button)
        next_item = slivers(card, ink, scale)
        if next_item is not None:
            found.append(next_item)
        edge, told = (None if ground else edge_ink(inks.edge_of(image, scale, INK), card, scale)) or (None, True)
        if not told:
            untold.append(dict(row, box=box_of(card), at=edge))
            edge = None
        # What the facts already name as cut, or as inside the inset at that side, is not told twice.
        if edge is not None and not any('cut flat' in f['what'] or f['rule'] == 'inset' and f['what'][-4:] == edge['what'][-4:] for f in found):
            found.append(edge)
        results.extend(dict(row, box=box_of(card), **f) for f in found)
        if (round(card['w']), round(card['h'])) in LARGE:
            empty.append(dict(row, box=box_of(card), empty=round(1 - filled(ink, scale), 2)))
        if card['tier'] == 'natural' and natural is not None:
            results.extend(dict(row, box=box_of(card), **f) for f in against(image, f"{row['kind']}.{look.label}.{look.theme}.png", out, reference))
    results.extend(dict(row, box=box_of(cards[n]), **f) for n, f in growth(cards, row['kind']) + message_growth(cards))
    return results, empty, untold, len(cards)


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


def table(results, empty, untold=()):
    lines = rows_of(results)
    if empty:
        boxes = [f'{w}x{h}' for w, h in sorted(LARGE)]
        lines += ['', 'Empty share of the large boxes (a list, not findings):', '',
                  '| kind | style | state | theme | ' + ' | '.join(boxes) + ' |', '|---|---|---|---|' + '---|' * len(boxes)]
        looks = {}
        for e in empty:
            looks.setdefault((e['kind'], e['style'], e['state'], e['theme']), {})[e['box']] = f"{e['empty']:.0%}"
        lines += ['| ' + ' | '.join([*map(cell, look), *(at.get(b, '-') for b in boxes)]) + ' |' for look, at in looks.items()]
    if untold:
        looks = {}
        for u in untold:
            looks.setdefault((u['kind'], u['style'], u['state'], u['theme']), []).append(f"{u['box']} ({u['at']})")
        lines += ['', 'Drawings on the card\'s edge the render names no box for (a list, not findings: a graph runs there by design, a',
                  'cut drawing does not; the frame that draws it marks it a plot):', '', '| kind | style | state | theme | boxes |', '|---|---|---|---|---|']
        lines += ['| ' + ' | '.join([*map(cell, look), '; '.join(at)]) + ' |' for look, at in looks.items()]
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
    results, empty, untold, cards = [], [], [], 0
    for kind, look, sets in plan:
        found, room, unnamed, count = check(Look(kind, look, sets, shared, results_of, a.ground, a.out), a.reference, a.out)
        results += found
        empty += room
        untold += unnamed
        cards += count
    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, 'sizes.json'), 'w', encoding='utf-8') as f:
        json.dump({'findings': results, 'empty': empty, 'untold': untold}, f, indent=1, ensure_ascii=False)
    text = table(results, empty, untold)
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
