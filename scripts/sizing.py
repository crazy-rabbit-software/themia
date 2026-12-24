"""[S-20603] [S-14810] What the widget checks share of the sizing contract (docs/WIDGET-KIT.md 17), as the SDK states it: the
inset a side keeps, the least text and glyph, which of a card's items is alone in it, how little of a cut item may show, and the
raster a picture was drawn at. The item check, the gap check, the size check and the message rules read it here, never a number
of their own.
"""

INSET = 12.0  # FamilySpace.Inset: a side of 54 DIP and more
LEAST_INSET = 2.0  # FamilySpace.LeastInset: a side of 20
SMALL_INSET = 4.0  # FamilySpace.S1: what a small box keeps
LEAST_TEXT = 9.0  # ScaleFloor.Text
LEAST_GLYPH = 12.0  # ScaleFloor.Glyph
LEAST_SHOWN = 1 / 3  # of a cut item: less than a third of it is not drawn
TOL = 0.5  # DIP: layout rounding
SCALE = 1.5  # the renders' raster scale


def inset_at(length):
    """The inset at both ends of an axis `length` long (FamilySpace.InsetAt): 2 at 20, 5 at 30, 12 from 54 up."""
    return min(INSET, max(LEAST_INSET, length * 0.3 - 4))


def centred_inset_at(length):
    """The inset of a form whose few parts stand in the middle of the card (FamilySpace.CentredInsetAt): a tenth of the side."""
    return min(INSET, max(LEAST_INSET, length / 10))


def least_inset(width, height):
    """How near to a side, and to the top or foot, a card's letters may come, as (across, down). The design keeps the family's 12
    left and right, alike, in every box from 100 wide; a small box (narrower, one line of 20 high, or a low one under 160 wide)
    gives its words the room first, down to 4, and one under 40 to 2 (DESIGN-RULES D6 "less in small boxes" and its amendment
    "pick the wording first"; the finals' tables: 4 to 8 under 100 wide), and one under 50 to 2. Down, a card's lines start 4 to 8
    under its top and keep 4 free over its foot; under 50 high 2."""
    strip = width < 100 or height < 30 or height < 56 and width < 160
    return LEAST_INSET if width < 50 else SMALL_INSET if strip else INSET, LEAST_INSET if height < 50 else SMALL_INSET


def allowance(inset):
    """What a letter's side may stand inside a least inset by: a sixth of it, and at a small one two pixels at 150 % (a side bearing,
    a blurred edge; the finals write 3 for some strips)."""
    return max(min(1.4, inset / 3 + 0.05), inset / 6)


def slack(inset, most=4.0):
    """What a measure on the pixels may be off by against an inset: 4 DIP at the family's 12, less at a smaller one (a third)."""
    return min(most, inset / 3)


def scaled(side):
    """How far an item scaled up to its card may end short of it: it is laid on whole pixels before the scale."""
    return TOL + side / 200


def lone(card):
    """The one item that is the whole card (a reading, a tile, a list's headline): it takes its form from the card
    ([S-20604]), so what holds for a list's repeated items (their fixed size, from the top edge, the last cut) is not asked
    of it; nor does the card's edge cut it as it cuts a list's last item: one too large for its card is a fault. None for a
    card of several items, or of one that leaves room (a list of one)."""
    items = card.get('items') or []
    if len(items) != 1:
        return None
    i = items[0]
    wide, tall = scaled(card['w']), scaled(card['h'])
    whole = i['x'] <= TOL and i['y'] <= TOL and i['x'] + i['w'] >= card['w'] - wide and i['y'] + i['h'] >= card['h'] - tall
    return i if whole else None


def repeated(card):
    """The items that repeat (two or more laid by one panel), and a title bar (its row is the bar's, at its one size): their
    own padding stands at the card's edge in the inset's place."""
    items = card.get('items') or []
    count = {}
    for i in items:
        count[i['g']] = count.get(i['g'], 0) + 1
    return [i for i in items if i is not lone(card) and (count[i['g']] > 1 or i.get('cell') or i.get('cut') or i['t'] == 'HeadView')]


def sliver(item):
    """The share of a cut item that shows, where that is less than a third of it (it should not be drawn), else None. The item
    is cut along one axis or both; the smaller share counts."""
    if not item.get('cut'):
        return None
    shares = [item[a] / whole for a, whole in (('h', item.get('fh', item['h'])), ('w', item.get('fw', item['w']))) if whole > 0]
    least = min(shares, default=1.0)
    return least if least < LEAST_SHOWN - 0.01 else None


def draws(card, item):
    """Whether what shows of an item holds any text, glyph or picture."""
    return any(min(p['x'] + p['w'], item['x'] + item['w']) - max(p['x'], item['x']) > 1
               and min(p['y'] + p['h'], item['y'] + item['h']) - max(p['y'], item['y']) > 1
               for p in card.get('ink', []) + card.get('texts', []))


def raster(image_width, layout):
    """A picture's pixels a DIP: its width over the page's as laid out (a page past the renderer's longest side comes back
    scaled down)."""
    page = layout.get('page')
    return image_width / page[0] if page and page[0] > 0 else SCALE
