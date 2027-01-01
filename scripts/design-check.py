"""[S-20606] The design check: a widget kind in every style and state at every size, against the design rules that can be measured
(docs/WIDGET-RULES.md WR-170..WR-174, docs/WIDGET-KIT.md 17.6). Needs a Debug build of the app.

usage: python scripts/design-check.py --exe <Themia.exe> [--changed [range] | --kinds a,b | --all] [--styles s1,s2]
                                      [--states s1,s2 | --states all] [--sizes 60x60,30x400 | --sizes matrix] [--theme dark|light]
                                      [--ground transparent] [--out <dir>] [--jobs 2] [--timeout 120]

It draws what the size check draws (scripts/size-check.py: the same looks, boxes and pictures, so a second check on one build draws
nothing) and reads it the same way (scripts/cardfacts.py). The rules, each finding naming kind, style, state, theme, box and value:

- `step`: a text drawn, with every scale round it, at a size that is not one of the type steps (FamilyType), but for a least form of 9
  in a box Caption does not fit, and a clock's on the Transparent card, whose time is fitted to its box by whole sizes from Caption up
  ([S-21481]); a Hero step in a kind that is no face to be read across the room (`FACES`) nor one fact alone.
- `icon`: a font glyph drawn at a size other than 16, 32 or 48; a glyph that is the largest thing in a body with words or figures;
  a glyph or an item's picture that grows by a larger factor than the largest text from a smaller box to a larger. As warnings: a
  button's glyph that is the largest thing, an item's picture taller than the text beside it.
- `inflate`: a large box that shows no text, plot, picture or item the natural does not and only draws its text more than a step
  larger, or its glyph larger. Not asked of `FACES` nor of a kind that is one fact alone, whose figure takes the room (`one_fact`).
- `sides`: the body's left edge and its right-aligned right edge at different distances from the card's, or the body's left edge off
  the title's; the same of a list's rows (their lead, their trailing part). A row starts and ends with what the picture shows drawn at its
  height (a stripe, a disc, a button's ground), not with its letters alone. On the Transparent card each of them on the card's edge.
- `flip`: the headline centred in one box and at the left in another of one style, but for one object alone (two lines at most).
- `echo`: a text of the body that says the title bar's words again, not one that names another fact with them ("Sun at noon").

A list, never a finding: whether a title bar stands at the natural size, and the boxes it gives way in.

What is right-aligned is seen, not guessed: a text or glyph that keeps its distance to the right edge in boxes of different widths
(or in two rows of one list), so a run at one width judges no right side.

Writes <out>/design.json (every finding, every look's title bar), <out>/design.md (one table to hand to a builder: one row a fault
with its boxes) and links the pictures into <out>/png. Exits 1 on a fault (a warning alone passes).
"""
import argparse
import json
import os
import sys

import numpy as np

import renders
import sizing
from cardfacts import (FAULT, LARGE, WARNING, Look, add_look_arguments, box_of, cell, finding, foot, graphs, middle_in, name, panels,
                       parts, plan_of, render, right, table as rows_of, words)

# The kinds whose face is read from across the room, so the Hero steps are theirs. The design specs decide its members.
FACES = {'clock', 'date', 'alarm', 'countdown', 'stopwatch', 'pomodoro', 'focusSession', 'text', 'quote', 'header', 'icon', 'weatherNow'}
# The kinds whose items' pictures are their content, at the Item size the user chose; and the kind that is a glyph.
FILES = {'fence', 'folder', 'recentFiles', 'fileQuery'}
GLYPH_KIND = 'icon'
# The kinds whose glyph is the reading itself (rain, a moon), 16 or 32 by the form (D3 c; the weather finals name them).
SKY = {'weatherNow', 'weatherForecast', 'moon'}
# The kind whose sky is its largest part, on the Hero steps in a large card (owner, 2027-01-01, WR-244: "bigger icon"; [S-24911]).
LARGE_SKY = 'weatherNow'

FITTED = 'clock'  # the kind whose time is fitted to its box where no card is under it

STEPS = (12, 14, 20, 28, 40)  # FamilyType.Sizes up to BigCap
HERO = (68, 96, 136, 192)  # FamilyType's Hero steps
LINES = {12: 16, 14: 20, 20: 28, 28: 36, 40: 52, 68: 92, 96: 128, 136: 180, 192: 252}  # FamilyType's line of each step
ICONS = (16, 32, 48)  # FamilyShape.Icons
BOXES = LARGE | {(400, 400)}  # what `inflate` judges
OFF = 0.2  # DIP: a size this near a step is the step (a face is laid on whole pixels before its scale)
EVEN = 1.0  # DIP: two edges this near are one
SIDES = 1.5  # DIP: a last letter's bearing on top of it
FULL = 54  # DIP: from here up a side has the family's whole inset (FamilySpace.InsetAt)
ARTICLES = {'a', 'an', 'the'}
COPULAS = {'is', 'are', 'was', 'has'}
FAR = 40  # DIP: what ends farther than this from the edge is not laid at it
WIDER = 20  # DIP: boxes this much apart in width tell what is right-aligned


def size(p):
    """A text's largest size as drawn, or a glyph's."""
    return p.get('fx', p['fs'])


def on(value, steps):
    return any(abs(value - s) <= OFF + 1e-9 for s in steps)


class Card:
    """What the rules ask of a card: its title bar, and the body without it, the problem marks and a message."""

    def __init__(self, card, ink=None, scale=1.0):
        self.card, self.w, self.h = card, card['w'], card['h']
        self.ink, self.scale, self.graphs = ink, scale, graphs(card)
        self.box = box_of(card)
        self.head = card.get('head')
        self.message = bool(card.get('messages'))
        in_head = lambda p: self.head is not None and middle_in(self.head, p)
        every = [p for p in parts(card) if not p['mark']]
        self.drawn = every
        self.leads = [p for p in card.get('leads') or [] if not in_head(p)]
        self.body = [p for p in every if not in_head(p)]
        # A monogram's letters are its picture's.
        self.texts = [p for p in self.body if 'tx' in p and not any(middle_in(l, p) for l in self.leads)]
        self.glyphs = [p for p in self.body if 'gl' in p]
        self.title = None
        if self.head is not None and words(self.head.get('tx', '')):
            says = words(self.head['tx'])
            self.title = next((p for p in every if in_head(p) and 'tx' in p and words(p['tx']) == says), None)
        self.panels = [[i for i in items if i['t'] != 'HeadView'] for items in panels(card).values()]
        self.repeated = [i for i in sizing.repeated(card) if i['t'] != 'HeadView']

    @property
    def headline(self):
        """The largest text of the body, the topmost of several."""
        return max(self.texts, key=lambda t: (round(size(t), 1), -t['y']), default=None)

    def left(self, p):
        """How far a part is from the card's left edge, as (least, most): its box, and its ink, which starts a side bearing in."""
        ink = p.get('box', p)
        return self.reach(p, 0, tuple(sorted((p['x'], ink['x']))))

    def right(self, p):
        ink = p.get('box', p)
        return self.reach(p, 1, tuple(sorted((self.w - right(p), self.w - right(ink)))))

    def reach(self, p, side, gap):
        """How far a part is from an edge, and what the picture shows drawn between it and the edge at its height with it: the
        stripe or disc that leads its row, the button round its letters. A graph under it is no part of it."""
        for b in self.card.get('ink', []):
            if b['t'] == 'Button' and middle_in(b, p):
                gap = min(gap[0], b['x'] if side == 0 else self.w - right(b)), gap[1]
        if self.ink is None or any(min(foot(g), foot(p)) - max(g['y'], p['y']) > 1 for g in self.graphs):
            return gap
        band = self.ink[max(0, int(p['y'] * self.scale)):int(foot(p) * self.scale) + 1]
        columns = np.nonzero(band.any(axis=0))[0]
        if not len(columns):
            return gap
        near = columns[0] / self.scale if side == 0 else self.w - (columns[-1] + 1) / self.scale
        return float(min(near, gap[0])), gap[1]


# ---- the rules on one card

def judge(kind, c, one_fact=False, bare=False):
    return steps(kind, c, one_fact, bare) + icons(kind, c) + echo(c)


def sizes_of(found, value):
    """The distinct sizes of the parts found, each with one that has it, the largest first."""
    seen = {}
    for p in sorted(found, key=lambda p: -value(p)):
        seen.setdefault(round(value(p), 1), p)
    said = [f'{at:g} {name(p)}' + (f" (set at {p['set']:g})" if 'set' in p else '') for at, p in seen.items()]
    return ', '.join(said[:3]) + (f' and {len(said) - 3} more sizes' if len(said) > 3 else '')


def steps(kind, c, one_fact=False, bare=False):
    allowed = STEPS + HERO
    found = []
    drawn = [p for p in c.drawn if 'tx' in p]
    # Of a text of two sizes (a value and its unit) the one off its step is told.
    off = [(p, at) for p in drawn for at in {p['fs'], size(p)} if not on(at, allowed) and not least_form(c, p, at)
           and not (bare and kind == FITTED and at >= STEPS[0] - OFF and on(at, (round(at),)))]
    if off:
        found.append(finding('step', 'a text off the type steps', sizes_of([dict(p, fs=at, fx=at) for p, at in off], size)))
    if kind not in FACES and not one_fact:
        hero = [p for p in drawn if on(size(p), HERO)]
        if hero:
            found.append(finding('step', 'a text on a Hero step, in a kind that is no face', sizes_of(hero, size)))
    return found


def least_form(c, p, at):
    """Whether a text of 9 stands in a box Caption does not fit: the least form's own size, 12 or 9 and nothing between."""
    if not on(at, (sizing.LEAST_TEXT,)):
        return False
    across, _ = sizing.least_inset(c.w, c.h)
    wide = p.get('box', p)['w'] * STEPS[0] / at
    return wide > c.w - 2 * across or c.h < LINES[STEPS[0]] + 2 or c.w < 50


def icons(kind, c):
    found = []
    if kind != GLYPH_KIND:
        off = [p for p in c.drawn if 'gl' in p and not on(p['fs'], ICONS + HERO if kind == LARGE_SKY else ICONS)]
        if off:
            found.append(finding('icon', 'a glyph off the icon steps', sizes_of(off, size)))
        found += [] if kind == LARGE_SKY else largest(c)
    if kind not in FILES:
        found += beside(c)
    return found


def largest(c):
    """The glyph that is larger than everything the body shows with it, or than the headline's line. A list's body is its items."""
    line = c.headline
    free = [g for g in c.glyphs if not any(middle_in(i, g) for i in c.repeated)]
    if line is None or not free:
        return []
    g = max(free, key=size)
    tall = LINES.get(min(LINES, key=lambda s: abs(s - size(line)))) * size(line) / min(LINES, key=lambda s: abs(s - size(line)))
    if size(g) <= tall + OFF:
        return []
    others = [t['w'] * t['h'] for t in c.texts] + [b['w'] * b['h'] for k in ('plots', 'pictures') for b in c.card.get(k) or []]
    value = f'{name(g)} {size(g):.0f}, {name(line)} {size(line):.0f}'
    if c.repeated or size(g) ** 2 <= max(others):
        return []  # an icon step beside or over a type step is the design's (D3)
    # Over a sentence in the middle it is that sentence's sign ("Loading", "No events"), at an icon step.
    if size(g) <= ICONS[1] + OFF and len(c.texts) <= 2 and all(foot(g) <= t['y'] + EVEN for t in c.texts):
        return []
    button = g.get('btn') or c.card.get('button')
    return [finding('icon', 'a button\'s glyph is the largest thing in the body' if button else 'a glyph is the largest thing in the body',
                    value, WARNING if button else FAULT)]


def beside(c):
    """An item's picture taller than the block of text that stands beside it (one over its text is a cell's)."""
    for item in c.repeated:
        if item.get('cut'):
            continue
        lines = [t for t in c.texts if middle_in(item, t)]
        for p in [l for l in c.leads if middle_in(item, l)] + [g for g in c.glyphs if middle_in(item, g) and not g.get('btn')]:
            by = [t for t in lines if min(foot(t), foot(p)) - max(t['y'], p['y']) > 1]
            if not by:
                continue
            block = max(foot(t) for t in lines) - min(t['y'] for t in lines)
            tall = size(p) if 'gl' in p else p['h']
            if tall > block + EVEN:
                return [finding('icon', "an item's picture taller than its text", f'{tall:.0f} beside {block:.0f}', WARNING)]
    return []


def echo(c):
    # A message's sentence ("No contacts") says what is missing, not the name again.
    if c.title is None or c.message:
        return []
    says = words(c.head['tx'])
    for t in c.texts:
        own = words(t['tx'])
        at = next((n for n in range(len(own) - len(says) + 1) if own[n:n + len(says)] == says), None)
        # The name in the name of another fact ("Sun at noon", "to full moon") is that fact's; beside a figure, or as what a
        # sentence is about, it is the name again.
        rest = [] if at is None else own[:at] + own[at + len(says):]
        held = at is not None and (COPULAS & set(rest) or all(w in ARTICLES or not w.isalpha() for w in rest))
        # A list's item that holds the word says something of its own; one that is the word may be a coincidence of its data.
        listed = any(middle_in(i, t) for i in c.repeated)
        if own == says or held and not listed:
            return [finding('echo', "the body says the title bar's words again", f'{name(t)} under "{c.head["tx"]}"', WARNING if listed else FAULT)]
    return []


# ---- one look over its sizes

def over(kind, cards, bare=False, one_fact=False):
    """The findings that need more than one box, as (the card's index, the finding)."""
    judged = [None if c.message else c for c in cards]
    found = [*growth(kind, judged), *sides(judged, bare), *flips(judged)]
    return found if kind in FACES or one_fact else found + inflated(judged)


def growth(kind, cards):
    """A glyph, or the picture of the items, that grew by more than the largest text did, once a box with the worst smaller box."""
    found = []
    for n, big in enumerate(cards):
        if big is None or big.headline is None:
            continue
        worst = {}
        for little in cards:
            if little is None or little is big or little.headline is None or little.w > big.w + 0.1 or little.h > big.h + 0.1:
                continue
            text = size(big.headline) / size(little.headline)
            for what, (was, now) in grown(kind, little, big).items():
                if now > was + OFF and now / was > text * 1.02 and now / was / text > worst.get(what, (0,))[0]:
                    worst[what] = (now / was / text, f'{was:.0f} to {now:.0f}, the text {size(little.headline):.0f} to {size(big.headline):.0f}, from {little.box}')
        found += [(n, finding('icon', f'{what} grows more than the text', value)) for what, (_, value) in worst.items()]
    return found


def grown(kind, little, big):
    out = {}
    if kind != GLYPH_KIND and kind not in SKY:
        # The glyph of a picture that is not there (a note for a cover) is the picture's.
        free = [[g for g in c.glyphs if not any(middle_in(p, g) for p in c.card.get('pictures') or [])] for c in (little, big)]
        for code in {g['gl'] for g in free[0]} & {g['gl'] for g in free[1]}:
            out[f'glyph {code}'] = tuple(max(size(g) for g in glyphs if g['gl'] == code) for glyphs in free)
    if kind not in FILES and little.leads and big.leads:
        out["an item's picture"] = tuple(max(l['h'] for l in c.leads) for c in (little, big))
    return out


def next_step(at):
    """The step after the one a size stands on (or stands over)."""
    return next((s for s in STEPS + HERO if s > at + OFF), float('inf'))


def inflated(cards):
    natural = next((c for c in cards if c is not None and c.card['tier'] == 'natural'), None)
    if natural is None or natural.headline is None:
        return []
    found = []
    was = size(natural.headline)
    icon = max((size(g) for g in natural.glyphs), default=0)
    said = {w for t in natural.drawn if 'tx' in t for w in words(t['tx'])}
    for n, c in enumerate(cards):
        if c is None or c is natural or (round(c.w), round(c.h)) not in BOXES or c.headline is None:
            continue
        now = size(c.headline)
        adds = any(w not in said for t in c.texts for w in words(t['tx'])) or len(c.repeated) > len(natural.repeated) \
            or any(len(c.card.get(k) or []) > len(natural.card.get(k) or []) for k in ('plots', 'pictures'))
        glyph = max((size(g) for g in c.glyphs), default=0)
        # One step larger is the form's own (a line's name at Body, a block's figure at Title); more, with nothing added, is inflated.
        text = now > next_step(was) + OFF and any(w.isalnum() for w in words(c.headline['tx']))
        if not adds and (text or icon and glyph > icon + OFF):
            what = f'text {was:.0f} to {now:.0f}' if text else f'glyph {icon:.0f} to {glyph:.0f}'
            found.append((n, finding('inflate', 'shows nothing the natural size does not, only larger', what)))
    return found


# ---- the frame

def key_of(p):
    return ('gl', p['gl']) if 'gl' in p else ('tx', words(p['tx'])) if 'tx' in p else ('lead',)


def apart(a, b):
    """How far two distances are apart, each a (least, most): 0 where they meet."""
    return max(0.0, a[0] - b[1], b[0] - a[1])


def ends(cards):
    """Where each text and glyph ends in every box: what keeps one distance to the right over boxes of different widths is
    right-aligned. {its key: [(the card's width, its own, distance)]}"""
    out = {}
    for c in cards:
        if c is not None and c.w >= FULL:
            for p in c.body:
                if not filling(p):
                    out.setdefault(key_of(p), []).append((c.w, p['w'], c.right(p)))
    return out


def filling(p):
    """Whether a text is cut or wider than its room: it ends where its room does and tells nothing of where it is laid."""
    return 'kept' in p or 'need' in p


def ended(c, p, at, column=()):
    """Whether a part is right-aligned: at this distance from the right in a wider or narrower box too, drawn as large, or in another row of its
    list, where it starts elsewhere."""
    mine = c.right(p)
    same = lambda gap: abs(mine[0] - gap[0]) <= 0.5 and abs(mine[1] - gap[1]) <= 0.5
    # What starts on the left inset stands there, wherever it ends.
    if filling(p) or mine[0] > min(FAR, c.w / 2) or p['x'] <= sizing.INSET + EVEN:
        return False
    # Two boxes may agree by chance (a text at 52 of 160 and at 12 of 120): more widths must agree than do not.
    others = [(w, bool(same(gap))) for w, own, gap in at.get(key_of(p), []) if abs(w - c.w) >= WIDER and abs(own - p['w']) <= EVEN]
    agree, not_so = ({w for w, yes in others if yes is which} for which in (True, False))
    if len(agree) > len(not_so - agree):
        return True
    # And so may two rows: half of a list's rows must end there.
    rows = {id(q['item']) for q in column if q.get('item') is not None}
    ends_there = {id(q['item']) for q in column if q is not p and abs(c.right(q)[0] - mine[0]) <= 0.5
                  and apart(c.left(q), c.left(p)) > 2 and not filling(q)}
    return bool(ends_there) and len(ends_there | {id(p['item'])}) >= len(rows) / 2


def mid(distance):
    return f'{distance[0]:.0f}' if distance[1] - distance[0] < 1 else f'{distance[0]:.0f}..{distance[1]:.0f}'


def sides(cards, bare=False):
    at = ends(cards)
    found = []
    for n, c in enumerate(cards):
        if c is None or c.w < FULL:
            continue
        title = c.left(c.title) if c.title is not None else None
        for who, start, end, ground in frames(c, at):
            if bare:
                # On no card the outer edge is the card's own: a row's fill where it has one, else what it shows.
                for side, gap in (('left', ground[0] if ground else start), ('right', ground[1] if ground else end)):
                    if gap is not None and gap[0] > EVEN:
                        found.append((n, finding('sides', f'{who} off the {side} edge of a card with no ground', f'{mid(gap)}')))
            if start is not None and end is not None and apart(start, end) > SIDES:
                found.append((n, finding('sides', f'{who} not as far from the left as from the right', f'{mid(start)} left, {mid(end)} right')))
            line = ground[0] if bare and ground else start
            if title is not None and line is not None and apart(title, line) > EVEN:
                found.append((n, finding('sides', f"{who} off the title's edge", f'{mid(line)}, the title {mid(title)}')))
        if bare and title is not None and title[0] > EVEN:
            found.append((n, finding('sides', 'the title off the left edge of a card with no ground', mid(title))))
    return found


def frames(c, at):
    """What has a left and a right edge in a card: its body outside the items that repeat, and each list of rows as wide as the
    card, as (who, left, right, the row's ground's (left, right) or None); a distance is None where nothing tells it."""
    def nearest(parts_, side):
        return min((side(p) for p in parts_), key=lambda d: d[0], default=None)

    free = [f for k in ('plots', 'pictures', 'fields', 'heads') for f in c.card.get(k) or []]
    # A graph behind its reading leaves the reading in its item; what stands in no item is the plot's own label.
    body = [p for p in c.body if not any(middle_in(i, p) for i in c.repeated)
            and (p['item'] is not None or not any(middle_in(f, p) for f in free))]
    tail = [p for p in body if ended(c, p, at)]
    lead = [p for p in body if not centred(c.left(p), c.right(p)) and p not in tail] + \
           [l for l in c.leads if not any(middle_in(i, l) for i in c.repeated)]
    out = [('the body', nearest(lead, c.left), nearest(tail, c.right), None)]
    for items in c.panels:
        rows = [i for i in items if i['w'] >= 0.9 * c.w]
        if len(rows) < 2:
            continue
        held = [p for p in c.body if any(middle_in(i, p) for i in rows)]
        pictures = [l for l in c.leads if any(middle_in(i, l) for i in rows)]
        tail = [p for p in held if ended(c, p, at, held)]
        # The letters of a monogram stand in it; the picture is the lead.
        lead = pictures + [p for p in held if p not in tail and not any(middle_in(l, p) for l in pictures)]
        lead = [p for p in lead if not centred(c.left(p), c.right(p))]
        fills = [i for i in rows if i.get('fill')]
        ground = (nearest(fills, c.left), nearest(fills, c.right)) if fills else None
        out.append(("a row's content", nearest(lead, c.left), nearest(tail, c.right), ground))
    return out


def centred(left, end):
    return apart(left, end) <= 2 and left[0] > sizing.INSET + 2


def aligned(c):
    """Where the line of the headline stands: 'centred', 'left', or None where it fills its card or stands elsewhere, and in a
    form under 100 wide, which is centred by design."""
    line = c.headline
    if line is None or c.w < 100 or c.h < 40 or any(middle_in(i, line) for i in c.repeated):
        return None
    row = [p for p in c.body + c.leads if min(foot(p), foot(line)) - max(p['y'], line['y']) > 0.3 * min(p['h'], line['h'])
           and not any(middle_in(i, p) for i in c.repeated)]
    if len(row) > 3:  # a month's days, a scale
        return None
    left, end = min(c.left(p) for p in row), min(c.right(p) for p in row)
    if centred(left, end):
        # One object (a figure, with a line or a glyph over or under it) stands centred; so does a sentence with its button.
        said = [t for t in c.texts if not t.get('btn')]
        rows = {round((t['y'] + foot(t)) / 2 / 6) for t in said}
        return None if min(len(rows), len(said)) <= 2 and not c.repeated else 'centred'
    return 'left' if left[0] <= sizing.inset_at(c.w) + 2 and end[0] > left[1] + 8 else None


def flips(cards):
    """The boxes whose headline stands otherwise than at the natural size (else than at the left)."""
    stands = [aligned(c) if c is not None else None for c in cards]
    if len({s for s in stands if s}) < 2:
        return []
    natural = next((s for c, s in zip(cards, stands) if c is not None and c.card['tier'] == 'natural' and s), None)
    usual = natural or 'left'  # D6: centred is the least forms'
    other = next(c for c, s in zip(cards, stands) if s == usual)
    where = 'natural' if natural else other.box
    words_of = {'left': 'at the left', 'centred': 'centred'}
    return [(n, finding('flip', f'the headline {words_of[s]}, {words_of[usual]} elsewhere', f'{name(cards[n].headline)}; {words_of[usual]} at {where}'))
            for n, s in enumerate(stands) if s and s != usual]


def head_of(cards):
    """Whether the natural size has a title bar, and the boxes that have none."""
    natural = next((c for c in cards if c.card['tier'] == 'natural'), None)
    without = [c for c in cards if c.head is None]
    if len(without) == len(cards):
        return {'natural': False, 'without': 'every box'}
    order = sorted(without, key=lambda c: c.w * c.h)
    return {'natural': natural is not None and natural.head is not None, 'without': ', '.join(c.box for c in order) or 'none'}


# ---- the run

def one_fact(entry):
    """Whether a kind shows one fact alone, whose figure takes the spare room step by step up to Hero (the ruling of review round 10):
    a single metric, as the catalog says, but for the next hour's rain, whose card is its chart."""
    return bool(entry.get('metric')) and entry.get('id') != 'rainNextHour'


def check(look, bare, alone=False):
    kind = look.row['kind']
    cards = [Card(c, ink, scale) for c, ink, scale in zip(look.cards, look.faint, look.scales)]
    results = list(look.failures)
    for c in cards:
        results += [dict(look.row, box=c.box, **f) for f in judge(kind, c, alone, look.theme.endswith('-transparent'))]
    results += [dict(look.row, box=cards[n].box, **f) for n, f in over(kind, cards, bare, alone)]
    return results, [dict(look.row, **head_of(cards))] if cards else []


def table(results, heads):
    lines = rows_of(results)
    if heads:
        lines += ['', 'The title bar (a list, not findings):', '', '| kind | style | state | theme | at the natural size | boxes without |', '|---|---|---|---|---|---|']
        lines += ['| ' + ' | '.join(cell(c) for c in (h['kind'], h['style'], h['state'], h['theme'], 'yes' if h['natural'] else 'no', h['without'])) + ' |' for h in heads]
    return '\n'.join(lines) + '\n'


def main():
    root = renders.repo_root()
    ap = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    renders.add_arguments(ap)
    add_look_arguments(ap)
    ap.add_argument('--out', default=os.path.join(root, 'TestResults', 'design-check'))
    a = ap.parse_args()
    shared = renders.open_renders(a, a.theme)
    kinds, _ = renders.pick(a, shared)
    plan = plan_of(a, shared, kinds)
    results_of = render(plan, shared, a.ground)
    results, heads, cards = [], [], 0
    entries = {k['id']: k for k in shared.catalog()}
    for kind, look, sets in plan:
        drawn = Look(kind, look, sets, shared, results_of, a.ground, a.out)
        found, bar = check(drawn, bool(a.ground), one_fact(entries[kind]))
        results += found
        heads += bar
        cards += len(drawn.cards)
    os.makedirs(a.out, exist_ok=True)
    with open(os.path.join(a.out, 'design.json'), 'w', encoding='utf-8') as f:
        json.dump({'findings': results, 'heads': heads}, f, indent=1, ensure_ascii=False)
    text = table(results, heads)
    with open(os.path.join(a.out, 'design.md'), 'w', encoding='utf-8') as f:
        f.write(text)
    faults = [r for r in results if r['level'] == FAULT]
    sys.stdout.reconfigure(encoding='utf-8')
    print(f'design-check: {len(faults)} faults and {len(results) - len(faults)} warnings in {len({r["kind"] for r in results})} of {len(kinds)}'
          f' kinds, {cards} cards of {len(plan)} looks ({shared.drawn} pages drawn in {shared.seconds:.0f} s, the rest from the cache)')
    print(text if len(text) < 20000 else f'the table: {os.path.join(a.out, "design.md")}')
    sys.exit(1 if faults else 0)


if __name__ == '__main__':
    main()
