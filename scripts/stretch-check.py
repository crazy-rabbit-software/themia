"""[S-19323] The stretch check: a view shown on a display of another shape than the screen it was made on keeps that
screen's grid, stretched over the display, its content at one zoom (SPEC [S-19300]..[S-19308], docs/WIDGET-RULES.md
WR-88). Every kind is drawn as on the screen it was made on and as on a display whose cells are longer down (1, 1.2) and
across (1.34, 1) (`--render widget ... --cells <across>,<down>`, [S-19320]), and the two are compared. Needs a Debug build.

usage: python scripts/stretch-check.py --exe <Themia.exe> [--changed [range] | --kinds a,b | --all] [--out <dir>]
                                       [--jobs 2] [--timeout 120] [--cache <dir>]
       python scripts/stretch-check.py --self-test   # the judge's rules on made-up cards, no render

The owner, 2026-12-13: "try to make it so that the widgets actually fill the space and not just have an empty space on
the bottom or anywhere else."; "it should not stretch the elements in a way that their contents are distorted."; "the
shape of an image or icon should keep its aspect rati, this is what i meant? a text may be a little longer or shorter
because less fits for example". Accepted the same day: faces of a fixed shape (clock, gauges, quick toggles) keep their
shape and stand centred in their box.

The kinds: what a change touches (`--changed`, the default), `--kinds` or `--all`; each kind in its first state, in its
default style and every other style (the catalog's `styles`: a style lays its items out its own way), at its natural size
and its large one (the range's `natural` and `max`), from the one cached render pass every check shares
(scripts/renders.py, [S-14341]): the unstretched pictures are the item check's own. For each card it judges, from the
layout JSON ([S-12831]):

- Same content: the stretched card shows the same items as the unstretched one (same count, same order). Stretch never
  adds or drops an item.
- Fill: the room the items leave at the card's foot and right edge, and between them, is no more than the unstretched
  room times that axis's stretch (a device pixel of tolerance); a card with no items is judged by all its ink. An item of
  whole cells is as many cells as before, each stretched: its box is the unstretched one times the stretch per axis.
- No distortion: no glyph, picture, ring, arc or text is drawn wider or taller than its shape: nothing in the stretched
  card is scaled more along one axis than the other, and no image, view box or drawing fills a box of another shape
  (`Stretch.Fill`); the layout's `distort` names each ([S-19321]).
- Fixed-shape faces (a look whose sizing scales as one: the catalog's `rooms` says `Face` for that style, [S-19322]:
  `ScalesAsOne`, `StretchRoom.Face`, which the gauges, the clock's styles and every one-readout block state) drawn with no
  items may fill their card all the same (a sky's curve, a quote wrapped wider: Fill passes, nothing distorted); one that
  does not fill keeps its shape (each glyph, picture, ring and button its own aspect ratio, a text
  longer or shorter as less fits; with no such part, the box of its letters) and stands centred (a face with a picture:
  its pictures, the chrome over them aside) in the stretched room (at the card's content alignment across, the layout's `align`).
  A face of items (a tile, a quick toggle, a single metric's row) is judged as items: its items follow the stretched cells.
  A card that shows the message base (`messages`) stands centred by the message's own rule (WR-52) and is judged as a face.
- A picture of no items and no plot (room `Picture`: an icon's glyph, a stream's frame) keeps its aspect ratio (owner: "the
  shape of an image or icon should keep its aspect rati") and is judged as a face; a chart's plot fills (Fill).
- An axis the look keeps (`keepsHeight`, `keepsWidth` after its room: one row of controls, a level row) keeps its natural
  extent on that axis: a card of no items stretched along it is judged as a face (its shape, centred), never by Fill.
- [S-19337] What stands in an item keeps its extent down (its lines, its bar, a tile's parts; across too where the look keeps
  its width): on cells stretched along that axis it either reaches as far into the stretched item as it did, each side at
  most its plain room times the stretch (a row list's bar standing in its column), or stands centred in the item, the room
  the stretch adds shared over and under it (owner, accepted 2026-12-13: "faces of a fixed shape ... keep their shape and
  stand centred in their box"); a tile or a row whose parts stay at the top over an empty band fails. Its parts: the texts
  and held readings by their letters, pictures, fields and bars (the dump's `bars`, [S-19336]) whose middle is in the item;
  a cut item is not judged.
- [S-19337] A face that fills its stretched card does so without a hole: along the stretch, each room between its parts
  (texts, glyphs, buttons, bars, pictures) is at most its plain room times the stretch; the part that has a length (a seek
  bar) takes what the stretch adds, never a band before the buttons.
- [S-19339] What is not one item's content is judged by its own rule, by a fact the view states and the dump writes: an
  item that holds a list of its own (item `content` "list": a calendar day's events) by the list rule, its list from its
  top; what stands in a span of time (`spans`: a timeline's event block) as the span's, its text at its start; a desktop
  icon's cell (item `content` "icon": a fence's body) as Windows draws it, as a desktop icon. A part the item's edge cuts
  (its box clipped there) is left out of the centring. The hole rule holds only along an axis where the face has a part
  with a length (a bar, a plot: no owner sentence); a dump that writes no `bars` is taken to have one.
- A size that is not the content's to give (room `None`: a desktop icon, the desktop's own cell) keeps its shape and
  stands where the desktop puts an icon in its cell: its shape is judged, not its place.

Writes <out>/stretch.json (every kind x look x stretch x card with its findings) and <out>/stretch.md, prints the
findings and exits 1 on any.
"""
import argparse
import json
import math
import os
import sys

import renders

STRETCHES = [('down', '1,1.2', 1.0, 1.2), ('across', '1.34,1', 1.34, 1.0)]
TIERS = ('natural', 'max')
SIZES = 'range'
TOL = 0.05  # DIP: float noise on top of a device pixel
SHAPE = 0.03  # a fixed-shape face's ink box may differ in aspect by this much (antialiasing, a held text's letters)
CENTRE = 2.0  # DIP: a fixed-shape face's leftover on one side against the other


def job(kind, state, style, cells=None):
    flags = ('--transparent',) if cells is None else ('--transparent', '--cells', cells)
    return renders.Job(kind, state, SIZES, flags, style)


def union(boxes):
    boxes = [b for b in boxes if b.get('w', 0) > 0.01 and b.get('h', 0) > 0.01]
    if not boxes:
        return None
    x0 = min(b['x'] for b in boxes)
    y0 = min(b['y'] for b in boxes)
    x1 = max(b['x'] + b['w'] for b in boxes)
    y1 = max(b['y'] + b['h'] for b in boxes)
    return {'x': x0, 'y': y0, 'w': x1 - x0, 'h': y1 - y0}


def clip(box, card):
    """A box as it shows inside its card."""
    x0, y0 = max(0.0, box['x']), max(0.0, box['y'])
    x1, y1 = min(card['w'], box['x'] + box['w']), min(card['h'], box['y'] + box['h'])
    return {'x': x0, 'y': y0, 'w': max(0.0, x1 - x0), 'h': max(0.0, y1 - y0)}


def ink_of(card):
    """Everything drawn in the card: its items, the ink outside them, the texts in them, plots, pictures, fields, holds."""
    parts = []
    for key in ('items', 'ink', 'texts', 'plots', 'pictures', 'fields', 'holds', 'messages', 'bars'):
        parts += [clip(b, card) for b in card.get(key, [])]
    return union(parts)


PARTS = ('ink', 'texts', 'plots', 'pictures', 'fields', 'holds', 'messages', 'bars')
CONTENT = ('texts', 'ink', 'pictures', 'holds', 'fields', 'bars')


def parts_in(item, card):
    """[S-19337] What stands in an item: each part of the card whose middle is inside the item's box, a text and a held
    reading by its letters (the dump's `ink`, where it has them: a readout scaled to fill stands on its ink, not its line's
    leading), every other part by its box; keyed by its list and place in it, so a plain card's part meets its stretched one."""
    def inside(box, mx, my):
        return box['x'] <= mx <= box['x'] + box['w'] and box['y'] <= my <= box['y'] + box['h']

    parts = {}
    for key in CONTENT:
        for n, b in enumerate(card.get(key, [])):
            mx, my = b['x'] + b['w'] / 2, b['y'] + b['h'] / 2
            # [S-19339] What stands in a span of time (a timeline's event block, the dump's `spans`) is the span's, not the
            # item's under it: its text stands at its start, and a taller block shows more of it (WR-88, the owner: "a text
            # may be a little longer or shorter because less fits for example").
            if inside(item, mx, my) and not any(inside(span, mx, my) for span in card.get('spans', [])):
                parts[(key, n)] = clip(b.get('ink', b), card)
    return parts


def cut_by(item, part, axis):
    """[S-19404] Whether a part runs to the item's edge on an axis: the dump clips it there, so its box is not its extent (a
    readout's glyph, whose ink is its whole line box, over the card's top)."""
    lo, size = ('y', 'h') if axis == 'down' else ('x', 'w')
    return part[lo] <= item[lo] + 0.01 or part[lo] + part[size] >= item[lo] + item[size] - 0.01


def holes(card, axis):
    """[S-19337] The rooms between a card's parts along an axis, in order: what stands empty between one part and the next."""
    lo, size = ('y', 'h') if axis == 'down' else ('x', 'w')
    spans = sorted((b[lo], b[lo] + b[size]) for key in PARTS for b in (clip(c, card) for c in card.get(key, []))
                   if b['w'] > 0.01 and b['h'] > 0.01)
    found, reach = [], None
    for a, b in spans:
        if reach is not None and a > reach + TOL:
            found.append(a - reach)
        reach = b if reach is None else max(reach, b)
    return found


TEXTS = ('TextBlock', 'RichTextBlock')


def shapes_of(card):
    """A face's parts that have a shape of their own (a glyph, a picture, a ring, a button), each by its box; not texts,
    which may get longer or shorter (owner: "a text may be a little longer or shorter because less fits")."""
    return [b for key in ('ink', 'pictures') for b in card.get(key, []) if b.get('t') not in TEXTS]


def face_of(card):
    """What a face draws, by its shapes: every text by its letters (the dump's `ink` where it has them), every glyph,
    picture and drawing by its box; not the boxes laid round them (a text's line, a column). A face with a picture is
    its pictures: what stands over them (a badge, a bar of controls) is chrome laid along the card's edges."""
    images = [clip(b, card) for b in card.get('ink', []) + card.get('pictures', []) if b.get('t') == 'Image']
    if images:
        return union(images)
    parts = []
    for key in ('ink', 'texts', 'holds'):
        parts += [clip(b.get('ink', b), card) for b in card.get(key, [])]
    parts += [clip(b, card) for b in card.get('pictures', [])]
    return union(parts)


def rooms(box, card):
    """The room a box leaves to the card's edges: left, top, right, foot."""
    return (box['x'], box['y'], card['w'] - box['x'] - box['w'], card['h'] - box['y'] - box['h'])


def gaps(items, axis):
    """The room between a group's items along an axis, summed: what stands empty between two of them."""
    key, size = ('y', 'h') if axis == 'down' else ('x', 'w')
    total = 0.0
    groups = {}
    for i in items:
        groups.setdefault(i.get('g', 0), []).append(i)
    for group in groups.values():
        line = sorted(group, key=lambda i: (i[key], i['x'] if key == 'y' else i['y']))
        for a, b in zip(line, line[1:]):
            d = b[key] - (a[key] + a[size])
            if d > TOL:
                total += d
    return total


def full(i, axis):
    return i.get('fh', i['h']) if axis == 'h' else i.get('fw', i['w'])


def judge(plain, stretched, across, down, room):
    """The findings of one card drawn plain and stretched (across, down); room: the look's sizing room (catalog), its
    first word the room and after it the axes the look keeps ("Standard keepsHeight")."""
    words = (room or 'Standard').split()
    room, keeps = words[0], set(words[1:])
    found = []
    px = 1.0 / (stretched.get('scale') or 1) + TOL
    got = (stretched.get('across', 1), stretched.get('down', 1))
    if abs(got[0] - across) > 1e-3 or abs(got[1] - down) > 1e-3:
        found.append(f'the card was not drawn stretched ({got[0]:g}, {got[1]:g} for {across:g}, {down:g})')
        return found

    # No distortion: absolute, on the stretched card.
    for d in stretched.get('distort', []):
        found.append(f"distorted: {d['t']} at {d['x']:.0f},{d['y']:.0f} {d['w']:.0f}x{d['h']:.0f}")

    # Same content: the same items, in the same order.
    a = [i['t'] for i in plain.get('items', [])]
    b = [i['t'] for i in stretched.get('items', [])]
    if a != b:
        found.append(f'not the same items: {len(a)} unstretched, {len(b)} stretched'
                     + ('' if len(a) != len(b) else ' (another order)'))
        return found

    # A face of a fixed shape with no items: its shape and its place. Items are whole cells (a tile, a metric's row): they
    # follow the stretched cells whatever the face's room.
    messages = bool(plain.get('messages')) or bool(stretched.get('messages'))
    kept = (down > 1 and 'keepsHeight' in keeps) or (across > 1 and 'keepsWidth' in keeps)
    if room == 'None' and not messages:
        found += judge_face(plain, stretched, across, down, px, place=False)
        return found
    picture = room == 'Picture' and not plain.get('plots')
    fixed = messages or (not plain.get('items') and (room == 'Face' or kept or picture))
    if fixed:
        # A face may fill its card all the same (a sky's curve, a text that wraps wider): that is what the owner asked
        # for. Only a face that does not fill must keep its shape and stand centred.
        if judge_fill(plain, stretched, across, down, px):
            found += judge_face(plain, stretched, across, down, px)
        else:
            found += judge_holes(plain, stretched, across, down, px)
        return found

    # An item of whole cells is as many cells as before, each stretched.
    for n, (i, j) in enumerate(zip(plain.get('items', []), stretched.get('items', []))):
        for axis, k in (('w', across), ('h', down)):
            want = full(i, axis) * k
            if abs(full(j, axis) - want) > px + 0.5:
                found.append(f"item {n + 1} ({j['t']}) is {full(j, axis):.1f} {'wide' if axis == 'w' else 'tall'}, "
                             f'not {full(i, axis):.1f} x {k:g} = {want:.1f}')
                break
        else:
            continue
        break

    return found + judge_fill(plain, stretched, across, down, px) + judge_contents(plain, stretched, across, down, px, keeps)


def judge_contents(plain, stretched, across, down, px, keeps):
    """[S-19337] What stands in each item, on an axis it keeps (down; across where the look keeps its width): it reaches into
    the stretched item as far as it did, or it stands centred in it."""
    axes = ([('down', down)] if down > 1 else []) + ([('across', across)] if across > 1 and 'keepsWidth' in keeps else [])
    found = []
    for n, (i, j) in enumerate(zip(plain.get('items', []), stretched.get('items', []))):
        if not axes:
            break
        if i.get('cut') or j.get('cut'):
            continue
        # [S-19339] A desktop icon's cell (a fence's body, the dump's item `content` "icon") keeps its icon at the cell's top
        # as Windows draws it, the grant the desktop icon has (room None): "Desktop icons keep Windows' look" (2026-11-19).
        if j.get('content') == 'icon':
            continue
        pp, sp = parts_in(i, plain), parts_in(j, stretched)
        for axis, k in axes:
            # [S-19404] A part the item's edge cuts in either card is left out of both: what is cut has no extent to centre.
            cut = {key for key in pp if cut_by(i, pp[key], axis)} | {key for key in sp if cut_by(j, sp[key], axis)}
            p = union([b for key, b in pp.items() if key not in cut])
            s = union([b for key, b in sp.items() if key not in cut])
            if p is None or s is None:
                continue
            lo, size = ('y', 'h') if axis == 'down' else ('x', 'w')
            pt, pf = p[lo] - i[lo], i[lo] + i[size] - p[lo] - p[size]
            st, sf = s[lo] - j[lo], j[lo] + j[size] - s[lo] - s[size]
            # [S-19339] An item that holds a list of its own (a day's events, the dump's item `content` "list") is judged by
            # the list rule: its list stands from its top and the room is under its last (WR-5: "there should not be a space
            # at the top"; WR-4: "the items stand from the content's top").
            if j.get('content') == 'list':
                if st > max(0.0, pt) * k + px:
                    found.append(f"item {n + 1} ({j['t']}): its list does not stand from its top {axis}: {st:.1f} over it "
                                 f'(unstretched {pt:.1f})')
                    return found
                continue
            if st <= max(0.0, pt) * k + px and sf <= max(0.0, pf) * k + px:
                continue
            ratio = s[size] / p[size] if p[size] > 2 else 1.0
            if abs((st - sf) - (pt - pf) * ratio) > CENTRE + px:
                over, under = ('over', 'under') if axis == 'down' else ('left of', 'right of')
                found.append(f"item {n + 1} ({j['t']}): what stands in it is not centred {axis}: {st:.1f} {over} it, {sf:.1f} "
                             f'{under} it (unstretched {pt:.1f}, {pf:.1f})')
                return found
    return found


def judge_holes(plain, stretched, across, down, px):
    """[S-19337] A face that fills its stretched card: no room between its parts grows past its plain room times the stretch."""
    found = []
    for axis, k in (('down', down), ('across', across)):
        if k <= 1 or not lengthy(stretched, axis):
            continue
        pg, sg = holes(plain, axis), holes(stretched, axis)
        pairs = list(zip(pg, sg)) if len(pg) == len(sg) else [(sum(pg), sum(sg))]
        for a, b in pairs:
            if b > a * k + px:
                found.append(f'a hole of {b:.1f} between the parts {axis}, more than {a:.1f} x {k:g} = {a * k:.1f}')
                break
    return found


def lengthy(card, axis):
    """[S-19339] Whether a face has a part with a length along an axis (a bar, a track, a plot: longer that way than across
    it), the part that could take the room a stretch adds. A row of a name at its start and a control at its end has none:
    the room between them is the row's own. No owner sentence states it. A dump that does not say where its bars are (a
    build before [S-19336]) is taken to have one, so the rule is never looser for knowing less."""
    if 'bars' not in card:
        return True
    lo, size, other = ('h', 'h', 'w') if axis == 'down' else ('w', 'w', 'h')
    return any(b[size] > b[other] for key in ('bars', 'plots') for b in card.get(key, []))


def judge_fill(plain, stretched, across, down, px):
    """Fill: the room at the foot and the right edge, and between the items, at most the plain room times the stretch."""
    found = []
    items = plain.get('items', [])
    p = union([clip(i, plain) for i in items]) if items else ink_of(plain)
    s = union([clip(i, stretched) for i in stretched.get('items', [])]) if items else ink_of(stretched)
    if p is None or s is None:
        return found
    _, _, pr, pf = rooms(p, plain)
    _, _, sr, sf = rooms(s, stretched)
    if sf > max(0.0, pf) * down + px:
        found.append(f'room at the foot {sf:.1f}, more than {pf:.1f} x {down:g} = {max(0.0, pf) * down:.1f}')
    if sr > max(0.0, pr) * across + px:
        found.append(f'room at the right {sr:.1f}, more than {pr:.1f} x {across:g} = {max(0.0, pr) * across:.1f}')
    for axis, k in (('down', down), ('across', across)):
        pg, sg = gaps(items, axis), gaps(stretched.get('items', []), axis)
        if sg > pg * k + px:
            found.append(f'room between the items {axis} {sg:.1f}, more than {pg:.1f} x {k:g}')
    return found


def judge_face(plain, stretched, across, down, px, place=True):
    """A fixed-shape face: its ink's box keeps its shape and stands centred in the stretched room (across: where the
    card's content alignment puts it); place False: its shape alone."""
    found = []
    p, s = face_of(plain), face_of(stretched)
    if p is None or s is None:
        return found
    # Its shape: each part of a shape of its own keeps it (paired in order, where both draw the same parts); else the box
    # of the whole face.
    ps, ss = shapes_of(plain), shapes_of(stretched)
    pairs = list(zip(ps, ss)) if ps and [b.get('t') for b in ps] == [b.get('t') for b in ss] else [(p, s)]
    for a, b in pairs:
        if a['w'] > 2 and a['h'] > 2 and b['w'] > 2 and b['h'] > 2:
            if abs(math.log((b['w'] / b['h']) / (a['w'] / a['h']))) > SHAPE and abs(b['w'] - a['w'] * b['h'] / a['h']) > 2 * px:
                what = 'face' if a is p else a.get('t', 'picture')
                found.append(f"the {what}'s shape changed: {a['w']:.1f}x{a['h']:.1f} unstretched, {b['w']:.1f}x{b['h']:.1f} stretched")
                break
    if not place:
        return found
    k = s['h'] / p['h'] if p['h'] > 2 else 1.0
    pl, pt, pr, pf = rooms(p, plain)
    sl, st, sr, sf = rooms(s, stretched)
    if down > 1 and abs((st - sf) - (pt - pf) * k) > CENTRE + px:
        found.append(f'the face is not centred down: {st:.1f} over it, {sf:.1f} under it (unstretched {pt:.1f}, {pf:.1f})')
    if across > 1:
        align = plain.get('align', 'center')
        if align == 'left':
            off, want = sl, pl * k
        elif align == 'right':
            off, want = sr, pr * k
        else:
            off, want = sl - sr, (pl - pr) * k
        if abs(off - want) > CENTRE + px:
            found.append(f"the face does not stand {'centred' if align == 'center' else 'at the ' + align} across: "
                         f'{sl:.1f} left of it, {sr:.1f} right (unstretched {pl:.1f}, {pr:.1f})')
    return found


def cards(path):
    try:
        with open(path, encoding='utf-8') as f:
            return {c['tier']: c for c in json.load(f)['cards']}
    except (OSError, ValueError, KeyError):
        return None


def looks_of(shared, kinds):
    """Each kind's first state in its default style and in every other style."""
    by_id = {k['id']: k for k in shared.catalog()}
    states = shared.states(kinds)
    out = {}
    for k in kinds:
        first = states[k][0]
        styles = (by_id.get(k) or {}).get('styles') or []
        out[k] = [(first, '')] + [(first, st) for st in styles[1:]]
    return out


def room_of(catalog, kind, style):
    entry = catalog.get(kind) or {}
    rooms_ = entry.get('rooms')
    if rooms_ is None:
        sys.exit('the catalog has no "rooms" (a build from before [S-19322]? rebuild src/Themia.App)')
    return rooms_.get(style, rooms_.get('', 'Standard'))


def check(kind, looks, drawn, out, catalog):
    rows = []
    for state, style in looks:
        plain = drawn[job(kind, state, style)]
        label = renders.Job(kind, state, style=style).label
        renders.place(plain, os.path.join(out, 'png', f'{kind}.{label}.plain.png'))
        p = cards(plain.layout) if plain.laid_out else None
        room = room_of(catalog, kind, style)
        for name, cells, across, down in STRETCHES:
            result = drawn[job(kind, state, style, cells)]
            png = os.path.join(out, 'png', f'{kind}.{label}.{name}.png')
            renders.place(result, png)
            row = {'kind': kind, 'look': label, 'stretch': name, 'room': room}
            s = cards(result.layout) if result.laid_out else None
            if p is None or s is None:
                row['error'] = 'render timed out' if (result.timed_out or plain.timed_out) else 'render failed'
                rows.append(row)
                continue
            row['cards'] = []
            for tier in TIERS:
                if tier not in p or tier not in s:
                    continue
                row['cards'].append({'tier': tier, 'w': s[tier]['w'], 'h': s[tier]['h'],
                                     'findings': judge(p[tier], s[tier], across, down, room)})
            rows.append(row)
    return rows


def self_test():
    """The judge's rules on made-up cards, each a case the owner's words decide."""
    def row(y, h=30.0, w=300.0, **k):
        return dict({'t': 'RowBlock', 'g': 0, 'x': 0.0, 'y': y, 'w': w, 'h': h}, **k)

    def card(items, w=300.0, h=100.0, across=1, down=1, **k):
        return dict({'w': w, 'h': h, 'scale': 1, 'across': across, 'down': down, 'items': items, 'ink': [], 'texts': [],
                     'align': 'center'}, **k)

    plain = card([row(0), row(30), row(60), row(90, h=10, fh=30, cut=True)])
    face = card([], ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 200, 'h': 40}])

    def text(x, y, w, h):
        return {'t': 'TextBlock', 'x': x, 'y': y, 'w': w, 'h': h}

    # [S-19337] A tile (its glyph, its title, its subtitle) and a row with its bar under it, as the item base lays them.
    def tile_texts(dy):
        return [text(16, 16 + dy, 20, 20), text(12, 44 + dy, 54, 20), text(12, 64 + dy, 54, 16)]

    cell = {'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 110, 'h': 100, 'cell': True}
    tile = card([cell], w=110, h=100, texts=tile_texts(0))

    def tiled(dy):
        return card([dict(cell, h=120)], w=110, h=120, down=1.2, texts=tile_texts(dy))

    def row_parts(dy):
        return {'texts': [text(56, 12 + dy, 100, 20), text(56, 32 + dy, 100, 16)],
                'bars': [{'x': 16, 'y': 60 + dy, 'w': 268, 'h': 4}]}

    bar_row = card([row(0, 80)], h=80, **row_parts(0))

    def barred(dy):
        return card([row(0, 96)], h=96, down=1.2, **row_parts(dy))

    column = {'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 60, 'h': 190, 'cell': True}
    standing = card([column], w=60, h=190, texts=[text(4, 12, 52, 20), text(4, 150, 52, 20)],
                    bars=[{'x': 26, 'y': 36, 'w': 8, 'h': 110}])
    standing_s = card([dict(column, h=228)], w=60, h=228, down=1.2, texts=[text(4, 12, 52, 20), text(4, 188, 52, 20)],
                      bars=[{'x': 26, 'y': 36, 'w': 8, 'h': 148}])

    # [S-19337] The music strip: its line, its times either side of its seek bar, its buttons on the card's end inset.
    def strip_card(w, grown, **k):
        bar = {'x': 245, 'y': 24, 'w': 103 + grown, 'h': 4}
        ink = [text(11, 16, 195, 20), text(218, 18, 19, 16), text(356 + grown, 18, 22, 16),
               {'t': 'Button', 'x': w - 112, 'y': 12, 'w': 100, 'h': 28}]
        return card([], w=w, h=52, ink=ink, bars=[bar], **k)

    strip = strip_card(506, 0)

    def strip_s(fills):
        return strip_card(678, 172 if fills else 0, across=1.34)

    # [S-19339] A row of a name at its start and a switch at its end: no part with a length, the room between is its own.
    def switch_card(w, **k):
        return card([], w=w, h=44, ink=[text(12, 14, 60, 16), {'t': 'ToggleSwitch', 'x': w - 52, 'y': 12, 'w': 40, 'h': 20}],
                    bars=[], **k)

    # A dump of a build that does not write its bars: the hole rule holds, as it knows of no part with a length.
    def unwritten(c):
        return {k: v for k, v in c.items() if k != 'bars'}

    # [S-19339] A day of a strip holding its events from its top, the room under its last; and the same list pushed down.
    day = {'t': 'Border', 'g': 0, 'x': 0, 'y': 0, 'w': 80, 'h': 200, 'content': 'list'}
    events = card([day], w=80, h=200, texts=[text(4, 4, 72, 16), text(4, 24, 72, 16), text(4, 44, 72, 16)])

    def day_s(dy):
        return card([dict(day, h=240)], w=80, h=240, down=1.2,
                    texts=[text(4, 4 + dy, 72, 16), text(4, 24 + dy, 72, 16), text(4, 44 + dy, 72, 16)])

    # [S-19339] A timeline's hour row (its label centred) with an event block over it: the block's text at its start, its time line showing
    # where the block grew taller.
    hour = {'t': 'Border', 'g': 0, 'x': 0, 'y': 0, 'w': 300, 'h': 60}
    timeline = card([hour], w=300, h=60, texts=[text(4, 23, 30, 14), text(60, 32, 200, 14)],
                    spans=[{'x': 56, 'y': 30, 'w': 240, 'h': 30}])
    timeline_s = card([dict(hour, h=72)], w=300, h=72, down=1.2,
                      texts=[text(4, 29, 30, 14), text(60, 38, 200, 14), text(60, 54, 200, 14)],
                      spans=[{'x': 56, 'y': 36, 'w': 240, 'h': 36}])
    unspanned, unspanned_s = ({k: v for k, v in c.items() if k != 'spans'} for c in (timeline, timeline_s))

    # [S-19339] A fence's icon cell, its icon at the top as Windows draws it.
    icon = {'t': 'Grid', 'g': 0, 'x': 0, 'y': 0, 'w': 80, 'h': 80, 'content': 'icon'}
    icon_cell = card([icon], w=80, h=80, texts=[text(24, 8, 32, 32), text(4, 44, 72, 28)])
    icon_cell_s = card([dict(icon, h=96)], w=80, h=96, down=1.2, texts=[text(24, 8, 32, 32), text(4, 44, 72, 28)])
    unmarked, unmarked_s = (dict(c, items=[{k: v for k, v in c['items'][0].items() if k != 'content'}]) for c in (icon_cell, icon_cell_s))
    cases = [
        ('rows on stretched cells, the last cut by the foot',
         plain, card([row(0, 36), row(36, 36), row(72, 36), row(108, h=12, fh=36, cut=True)], h=120, down=1.2), 'List', False),
        ('rows that kept their size: room at the foot',
         plain, card([row(0), row(30), row(60), row(90)], h=120, down=1.2), 'List', True),
        ('a row more on the stretched card',
         plain, card([row(0), row(30), row(60), row(90), row(120)], h=120, down=1.2), 'List', True),
        ('a short list leaves its room, stretched with it',
         card([row(0), row(30)]), card([row(0, 36), row(36, 36)], h=120, down=1.2), 'List', False),
        ('a picture filled out of its shape',
         plain, card([row(0, 36), row(36, 36), row(72, 36), row(108, h=12, fh=36, cut=True)], h=120, down=1.2,
                     distort=[{'t': 'Image filled', 'x': 0, 'y': 0, 'w': 10, 'h': 10}]), 'List', True),
        ('a face centred in a taller box', face,
         card([], h=120, down=1.2, ink=[{'t': 'TextBlock', 'x': 50, 'y': 40, 'w': 200, 'h': 40}]), 'Face', False),
        ('a face left on the top of a taller box', face,
         card([], h=120, down=1.2, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 200, 'h': 40}]), 'Face', True),
        ('a face whose glyph is drawn wider than its shape', face,
         card([], w=402, across=1.34, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 302, 'h': 40}],
              distort=[{'t': 'FontIcon scaled unevenly', 'x': 50, 'y': 30, 'w': 302, 'h': 40}]), 'Face', True),
        ('a face that fills its wider box (a text wrapped wider, a curve)', face,
         card([], w=402, across=1.34, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 302, 'h': 40}]), 'Face', False),
        ('a face of a fixed shape at the left of a wider box', face,
         card([], w=402, across=1.34, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 200, 'h': 40}]), 'Face', True),
        ('a face centred in a wider box', face,
         card([], w=402, across=1.34, ink=[{'t': 'TextBlock', 'x': 101, 'y': 30, 'w': 200, 'h': 40}]), 'Face', False),
        ('a card not drawn stretched', plain, plain, 'List', True, (1, 1.2)),
        ('a row of controls that keeps its height, centred in a taller box', face,
         card([], h=120, down=1.2, ink=[{'t': 'TextBlock', 'x': 50, 'y': 40, 'w': 200, 'h': 40}]), 'Standard keepsHeight', False),
        ('a row of controls that keeps its height, left on the top', face,
         card([], h=120, down=1.2, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 200, 'h': 40}]), 'Standard keepsHeight', True),
        ('a desktop icon at the top of its taller cell', face,
         card([], h=120, down=1.2, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 200, 'h': 40}]), 'None', False),
        ('a desktop icon drawn taller than its shape', face,
         card([], h=120, down=1.2, ink=[{'t': 'TextBlock', 'x': 50, 'y': 30, 'w': 200, 'h': 48}]), 'None', True),
        ('a tile pinned to the top of its taller cell', tile, tiled(0), 'Face', True),
        ('a tile centred in its taller cell', tile, tiled(10), 'Face', False),
        ('a row with a bar pinned to the top of its taller box', bar_row, barred(0), 'Standard keepsHeight', True),
        ('a row with a bar centred in its taller box', bar_row, barred(8), 'Standard keepsHeight', False),
        ('a row list whose standing bar takes the taller column', standing, standing_s, 'Standard keepsHeight', False),
        ('a strip whose seek bar kept its length, a hole before its buttons', strip, strip_s(False), 'Face', True),
        ('a strip whose seek bar takes the room the stretch adds', strip, strip_s(True), 'Face', False),
        ("a name and a switch at the row's ends, the room between its own", switch_card(321), switch_card(430, across=1.34),
         'Face', False),
        ('a strip of a dump with no bars written, a hole before its buttons', unwritten(strip), unwritten(strip_s(False)),
         'Face', True),
        ('a day holding its events from its top', events, day_s(0), 'List', False),
        ('a day whose events stand lower than they did', events, day_s(20), 'List', True),
        ('an hour row with an event block whose text stands at its start', timeline, timeline_s, 'List', False),
        ('the same row with no span named: its text pinned to the top', unspanned, unspanned_s, 'List', True),
        ("a fence's icon cell, its icon at the top", icon_cell, icon_cell_s, 'List', False),
        ("the same cell not named an icon's: pinned to the top", unmarked, unmarked_s, 'List', True),
        ('a readout whose glyph runs past the card top, centred as one',
         card([row(0, 60)], w=480, h=60, texts=[text(56, 0, 64, 59.5), text(156, 12, 134, 36), text(341, 37, 75, 9.3)]),
         card([row(0, 72)], w=480, h=72, down=1.2,
              texts=[text(56, 1.65, 64, 63.8), text(156, 18, 134, 36), text(341, 43, 75, 9.3)]), 'Face', False),
    ]
    failed = 0
    for name, p, s, room, finds, *asked in cases:
        across, down = asked[0] if asked else (s['across'], s['down'])
        got = judge(p, s, across, down, room)
        if bool(got) != finds:
            failed += 1
            print(f'FAIL {name}: {got}')
    print(f'stretch-check self-test: {len(cases) - failed} of {len(cases)} passed')
    sys.exit(1 if failed else 0)


def main():
    if '--self-test' in sys.argv[1:]:
        self_test()
    root = renders.repo_root()
    ap = argparse.ArgumentParser()
    renders.add_arguments(ap)
    ap.add_argument('--out', default=os.path.join(root, 'TestResults', 'stretch-check'))
    a = ap.parse_args()
    shared = renders.open_renders(a)
    kinds, _ = renders.pick(a, shared)
    os.makedirs(os.path.join(a.out, 'png'), exist_ok=True)
    catalog = {k['id']: k for k in shared.catalog()}
    looks = looks_of(shared, kinds)
    jobs = [job(k, s, st, cells) for k in kinds for s, st in looks[k] for cells in [None] + [c for _, c, _, _ in STRETCHES]]
    drawn = shared.render(jobs)
    rows = []
    for k in kinds:
        rows.extend(check(k, looks[k], drawn, a.out, catalog))
    with open(os.path.join(a.out, 'stretch.json'), 'w', encoding='utf-8') as f:
        json.dump(rows, f, indent=1)
    lines, total, hit = [], 0, set()
    for r in rows:
        if 'error' in r:
            lines.append(f"| {r['kind']} | {r['look']} | {r['stretch']} | - | {r['error']} |")
            total += 1
            hit.add(r['kind'])
            continue
        for c in r['cards']:
            for finding in c['findings']:
                lines.append(f"| {r['kind']} | {r['look']} | {r['stretch']} | {c['tier']} {c['w']:.0f}x{c['h']:.0f} | {finding} |")
                total += 1
                hit.add(r['kind'])
    with open(os.path.join(a.out, 'stretch.md'), 'w', encoding='utf-8') as f:
        f.write('| kind | look | stretch | card | finding |\n|---|---|---|---|---|\n')
        f.write('\n'.join(lines) + '\n')
    faces = sorted({f"{r['kind']}{'@' + r['look'].split('@')[1] if '@' in r['look'] else ''}" for r in rows if r.get('room') == 'Face'})
    print(f'stretch-check: {total} findings in {len(hit)} of {len(kinds)} kinds'
          f' ({shared.drawn} renders drawn in {shared.seconds:.0f} s, the rest from the cache);'
          f' {len(faces)} looks judged as fixed-shape faces (room Face)')
    for line in lines[:300]:
        print(' ', line)
    sys.exit(1 if total else 0)


if __name__ == '__main__':
    main()
