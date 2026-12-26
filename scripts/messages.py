"""[S-18675] The message base's rules as the checks judge them (scripts/item-check.py, scripts/gap-check.py), on the
`messages` the layout JSON writes for every MessageView that stands in place of a face (docs/WIDGET-RULES.md WR-44,
WR-52): a card that shows the message shows no items and no face, so the item and gap rules do not apply to it; these do.

- inset: every part (glyph, sentence, detail, action) stands at least the inset inside every edge of the card (a line, in a
  card or under a title bar of one line's height, inside its sides): the inset of a centred form, a tenth of the side, 12 from 120 up ([S-20603],
  scripts/sizing.py);
- centred: the parts' block is centred across and down the card (a line down its middle);
- the action is never cut (its natural width, the small one in a line);
- the sentence is not cut to one line in a stack where a second line fits under it;
- a message of one sentence has no closing full stop.
"""

import re

from sizing import centred_inset_at

TOL = 0.75
ROW = 30


def parts(message):
    return [message[k] for k in ('glyph', 'name', 'sentence', 'detail', 'action') if k in message]


def judge(card):
    """The findings for every message of a card (`w`, `h`, `messages`); empty where it has none or they all hold."""
    w, h = card['w'], card['h']
    found = []
    for m in card.get('messages', []) or []:
        boxes = parts(m)
        if not boxes:
            found.append('message drawn with no part')
            continue
        left = min(b['x'] for b in boxes)
        top = min(b['y'] for b in boxes)
        right = max(b['x'] + b['w'] for b in boxes)
        foot = max(b['y'] + b['h'] for b in boxes)
        bands = {'left': left, 'top': top, 'right': w - right, 'foot': h - foot}
        # A line stands in a card of one line's height: centred down it, the inset across alone. A sentence alone in the one row a list's title bar leaves
        # it ([S-24471]) does as well: it stands where that row's words do.
        row = len(boxes) == 1 and m.get('h', h) < h and m['h'] <= ROW + TOL
        edges = ('left', 'right') if m.get('form') == 'line' or row else tuple(bands)
        near = [f'{edge} {bands[edge]:.1f}' for edge in edges if bands[edge] < centred_inset_at(w if edge in ('left', 'right') else h) - TOL]
        if near:
            found.append('message inside the inset: ' + ', '.join(near))
        # Centred in its own box (the card's, or the list's under a tool line or a search box) where the dump has it.
        bx, by = m.get('x', 0.0), m.get('y', 0.0)
        bw, bh = m.get('w', w), m.get('h', h)
        own = {'left': left - bx, 'top': top - by, 'right': bx + bw - right, 'foot': by + bh - foot}
        if abs(own['left'] - own['right']) > 2 * TOL:
            found.append(f"message off centre across {own['left']:.1f}/{own['right']:.1f}")
        if abs(own['top'] - own['foot']) > 2 * TOL:
            found.append(f"message off centre down {own['top']:.1f}/{own['foot']:.1f}")
        if m.get('actionCut'):
            found.append('message action cut')
        if m.get('sentenceCut') and m.get('form') == 'stack' and m.get('lines', 1) < 2 and h - (foot - top) - 2 * centred_inset_at(h) >= 20 - TOL:
            found.append('message sentence cut where a second line fits')
        if re.fullmatch(r'[^.!?\u2026]+(?:\.[^\s.][^.!?\u2026]*)*\.', m.get('says', '').strip()):
            found.append(f"message of one sentence ends in a full stop: {m['says'].strip()}")
    return found


def self_test():
    def msg(**k):
        base = {'form': 'stack', 'tone': 'problem', 'glyph': {'x': 134, 'y': 40, 'w': 32, 'h': 32},
                'sentence': {'x': 100, 'y': 80, 'w': 100, 'h': 20}, 'action': {'x': 120, 'y': 112, 'w': 60, 'h': 28},
                'actionCut': False, 'sentenceCut': False, 'lines': 1}
        return dict(base, **k)

    cases = [
        ('a stack centred in its card', {'w': 300, 'h': 180, 'messages': [msg()]}, False),
        ('a stack at the card top', {'w': 300, 'h': 300, 'messages': [msg()]}, True),
        ('a stack inside the inset', {'w': 300, 'h': 110, 'messages': [msg(glyph={'x': 134, 'y': 4, 'w': 32, 'h': 32})]}, True),
        ('an action cut', {'w': 300, 'h': 180, 'messages': [msg(actionCut=True)]}, True),
        ('a sentence cut where a second line fits', {'w': 300, 'h': 180, 'messages': [msg(sentenceCut=True)]}, True),
        ('a sentence cut in a full stack', {'w': 300, 'h': 124, 'messages': [msg(sentenceCut=True, glyph={'x': 134, 'y': 12, 'w': 32, 'h': 32},
                                                                                sentence={'x': 100, 'y': 52, 'w': 100, 'h': 20},
                                                                                action={'x': 120, 'y': 84, 'w': 60, 'h': 28})]}, False),
        ('a line centred down a thin card', {'w': 300, 'h': 30, 'messages': [{'form': 'line', 'glyph': {'x': 80, 'y': 7, 'w': 16, 'h': 16},
                                                                                 'sentence': {'x': 104, 'y': 5, 'w': 116, 'h': 20}}]}, False),
        ('a sentence in the one row under a title bar', {'w': 160, 'h': 60, 'messages': [{'x': 0, 'y': 30, 'w': 160, 'h': 30, 'form': 'text',
                                                                                         'sentence': {'x': 55, 'y': 35, 'w': 50, 'h': 20}}]}, False),
        ('a sentence as low in a higher body', {'w': 160, 'h': 80, 'messages': [{'x': 0, 'y': 30, 'w': 160, 'h': 50, 'form': 'text',
                                                                                'sentence': {'x': 55, 'y': 55, 'w': 50, 'h': 20}}]}, True),
        ('a line off centre down', {'w': 300, 'h': 40, 'messages': [{'form': 'line', 'glyph': {'x': 80, 'y': 7, 'w': 16, 'h': 16},
                                                                        'sentence': {'x': 104, 'y': 5, 'w': 116, 'h': 20}}]}, True),
        ('one sentence without its full stop', {'w': 300, 'h': 180, 'messages': [msg(says='No output device')]}, False),
        ('one sentence with a full stop', {'w': 300, 'h': 180, 'messages': [msg(says='No output device.')]}, True),
        ('one sentence with a file name and a full stop', {'w': 300, 'h': 180, 'messages': [msg(says='Cannot read notes.txt.')]}, True),
        ('two sentences', {'w': 300, 'h': 180, 'messages': [msg(says='No output device. Plug one in.')]}, False),
        ('one that goes on', {'w': 300, 'h': 180, 'messages': [msg(says='Loading...')]}, False),
        ('no message', {'w': 300, 'h': 180}, False),
    ]
    failed = 0
    for name, card, finds in cases:
        if bool(judge(card)) != finds:
            failed += 1
            print(f'FAIL message: {name}: {judge(card)}')
    return len(cases), failed
