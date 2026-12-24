"""[S-14300] The ink of a card on a render: what the gap check and the size check measure on the pixels, one way for both."""
import numpy as np

LINE = 1.34  # DIP: the card's outline, with its antialiased corners
RING = 4  # pixels in from the edge: past the outline
SOLID = 40  # of 255: a pixel this opaque is the card's


def crop(picture, card, scale):
    """The card's pixels, at the box the render laid it in."""
    l, t = int(round(card['x'] * scale)), int(round(card['y'] * scale))
    r, b = int(round((card['x'] + card['w']) * scale)), int(round((card['y'] + card['h']) * scale))
    return picture[t:b, l:r]


def ground_of(pixels):
    """The card's own colour: the commonest right inside its outline (over the whole card a button that fills a small one, or
    a selected row, is commoner)."""
    ring = depth(shape_of(pixels), RING + 1)
    near = pixels[(ring > RING - 2) & (ring <= RING)]
    flat = (near if len(near) else pixels.reshape(-1, pixels.shape[2]))[:, :3].astype(int)
    keys, counts = np.unique((flat[:, 0] << 16) | (flat[:, 1] << 8) | flat[:, 2], return_counts=True)
    top = int(keys[counts.argmax()])
    return np.array([top >> 16, (top >> 8) & 255, top & 255])


def off_ground(pixels, least):
    """The pixels at least `least` (R, G and B summed) off the card's own colour; on a card with no ground, what is drawn."""
    if groundless(pixels):
        return pixels[..., 3] > least
    return np.abs(pixels[..., :3].astype(int) - ground_of(pixels)).sum(axis=2) > least


def groundless(pixels):
    """Whether the card has no ground of its own (the Transparent card): most of it lets the page through."""
    return (pixels[..., 3] <= SOLID).mean() > 0.5


def shape_of(pixels):
    """Where the card is: its ground, or its whole box where it has none."""
    solid = pixels[..., 3] > SOLID
    return np.ones_like(solid) if groundless(pixels) else solid


def depth(shape, most):
    """How many pixels each pixel of a shape is in from its edge, at most `most` (the picture's border counts as the edge)."""
    out = np.zeros(shape.shape, dtype=int)
    now = shape.copy()
    for _ in range(most):
        out += now
        padded = np.pad(now, 1)
        now = padded[1:-1, 1:-1] & padded[:-2, 1:-1] & padded[2:, 1:-1] & padded[1:-1, :-2] & padded[1:-1, 2:]
    return out


def ink_of(pixels, scale, least=60):
    """The card's ink: its pixels off its own colour, its rim (the outline, the rounded corners) left out, and a
    pixel on its own (a speck at the border of a scaled picture)."""
    rim = max(2, int(np.ceil(LINE * scale)))
    ink = off_ground(pixels, least) & (depth(shape_of(pixels), rim) >= rim)
    padded = np.pad(ink, 1).astype(int)
    h, w = ink.shape
    round_it = sum(padded[1 + dy:1 + dy + h, 1 + dx:1 + dx + w] for dy in (-1, 0, 1) for dx in (-1, 0, 1))
    return ink & (round_it > 1)


def bands_of(ink, scale):
    """The empty bands round the ink (left, top, right, foot, in DIPs), or None without any."""
    ys, xs = np.nonzero(ink)
    if len(xs) == 0:
        return None
    h, w = ink.shape
    return xs.min() / scale, ys.min() / scale, (w - 1 - xs.max()) / scale, (h - 1 - ys.max()) / scale


def edge_of(pixels, scale, least=60):
    """The ink on a card's edge, as a mask: the ring of pixels right inside its outline, along its sides and round its corners,
    where it is off the card's colour."""
    line = int(np.ceil(scale))  # the card's outline
    return (depth(shape_of(pixels), line + 2) == line + 1) & off_ground(pixels, least)
