"""[S-20603] [S-14810] What the widget checks share of the sizing contract (docs/WIDGET-KIT.md 17), as the SDK states it: the
inset a side keeps, the least text and glyph, which of a card's items is alone in it, how little of a cut item may show, and the
raster a picture was drawn at. The item check, the gap check, the size check and the message rules read it here, never a number
of their own.
"""

INSET = 12.0  # FamilySpace.Inset: a side of 54 DIP and more
LEAST_INSET = 2.0  # FamilySpace.LeastInset: a side of 20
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


def slack(inset, most=4.0):
    """What a measure on the pixels may be off by against an inset: 4 DIP at the family's 12, less at a smaller one (a third)."""
    return min(most, inset / 3)


def lone(card):
    """The one item that is the whole card (a reading, a tile, a list's headline): it takes its form from the card
    ([S-20604]), so what holds for a list's repeated items (their fixed size, from the top edge, the last cut) is not asked
    of it. None for a card of several items, or of one that leaves room (a list of one)."""
    items = card.get('items') or []
    if len(items) != 1:
        return None
    i = items[0]
    whole = i['x'] <= TOL and i['y'] <= TOL and i['x'] + i['w'] >= card['w'] - TOL and i['y'] + i['h'] >= card['h'] - TOL
    return i if whole and not i.get('cut') else None


def repeated(card):
    """The items that repeat (two or more laid by one panel), and a title bar (its row is the bar's, at its one size): their
    own padding stands at the card's edge in the inset's place."""
    items = card.get('items') or []
    count = {}
    for i in items:
        count[i['g']] = count.get(i['g'], 0) + 1
    return [i for i in items if count[i['g']] > 1 or i.get('cell') or i.get('cut') or i['t'] == 'HeadView']


def sliver(item):
    """The share of a cut item that shows, where that is less than a third of it (it should not be drawn), else None. The item
    is cut along one axis or both; the smaller share counts."""
    if not item.get('cut'):
        return None
    shares = [item[a] / whole for a, whole in (('h', item.get('fh', item['h'])), ('w', item.get('fw', item['w']))) if whole > 0]
    least = min(shares, default=1.0)
    return least if least < LEAST_SHOWN - 0.01 else None


def raster(image_width, layout):
    """A picture's pixels a DIP: its width over the page's as laid out (a page past the renderer's longest side comes back
    scaled down)."""
    page = layout.get('page')
    return image_width / page[0] if page and page[0] > 0 else SCALE
