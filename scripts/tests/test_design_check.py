"""[S-20606] The design check's rules on made-up cards (scripts/design-check.py, scripts/cardfacts.py): each a card that passes and one
that fails, and the edges of its tolerances. usage: python -m unittest discover -s scripts/tests"""
import importlib.util
import os
import re
import sys
import unittest

import numpy as np

SCRIPTS = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, SCRIPTS)

import cardfacts  # noqa: E402

spec = importlib.util.spec_from_file_location('design_check', os.path.join(SCRIPTS, 'design-check.py'))
check = importlib.util.module_from_spec(spec)
spec.loader.exec_module(check)


def text(words, x=12.0, y=20.0, w=40.0, h=None, fs=14.0, **k):
    return dict({'t': 'TextBlock', 'x': x, 'y': y, 'w': w, 'h': h or fs * 1.4, 'tx': words, 'fs': fs}, **k)


def glyph(code, x=12.0, y=20.0, fs=16.0, **k):
    return dict({'t': 'TextBlock', 'x': x, 'y': y, 'w': fs, 'h': fs, 'gl': code, 'fs': fs}, **k)


def card(*parts, w=200.0, h=100.0, tier=None, title=None, **k):
    """A card; `title`: with a title bar of 30 that says it."""
    texts, items = [], list(k.pop('items', []))
    if title:
        k['head'] = {'x': 0.0, 'y': 0.0, 'w': w, 'h': 30.0, 'tx': title}
        items.insert(0, {'t': 'HeadView', 'g': 99, 'x': 0.0, 'y': 0.0, 'w': w, 'h': 30.0})
        texts.append(text(title, x=k.pop('title_x', 12.0), y=5.0, h=20.0))
    return check.Card(dict({'tier': tier or f'{w:.0f}x{h:.0f}', 'x': 0.0, 'y': 0.0, 'w': w, 'h': h, 'items': items,
                            'ink': list(parts), 'texts': texts}, **k))


def whats(found):
    return [(f['rule'], f['level']) for f in (f[1] if isinstance(f, tuple) else f for f in found)]


def said(found):
    return [f['what'] for f in (f[1] if isinstance(f, tuple) else f for f in found)]


STEP, ICON = [('step', 'fault')], [('icon', 'fault')]


class Tokens(unittest.TestCase):
    def test_S20606_the_steps_are_the_sdks(self):
        folder = os.path.join(os.path.dirname(SCRIPTS), 'src', 'Themia.Sdk', 'Kit', 'Family')
        with open(os.path.join(folder, 'FamilyType.cs'), encoding='utf-8-sig') as f:
            source = f.read()
        const = {n: float(v) for n, v in re.findall(r'(\w+(?:Size|Line)) = (\d+)', source)}
        pairs = lambda field: [(float(a), float(b)) for a, b in re.findall(r'\((\d+), (\d+)\)', re.search(field + r' = \[(.*?)\];', source).group(1))]
        small = [(const[f'{n}Size'], const[f'{n}Line']) for n in ('Caption', 'Body', 'Title')]
        self.assertEqual(small + pairs('BigBase'), [(s, check.LINES[s]) for s in check.STEPS])
        self.assertEqual(pairs('HeroBase'), [(s, check.LINES[s]) for s in check.HERO])
        with open(os.path.join(folder, 'FamilySpace.cs'), encoding='utf-8-sig') as f:
            source = f.read()
        self.assertEqual([float(re.search(rf'double {n} = (\d+)', source).group(1)) for n in ('Icon', 'IconLarge', 'IconHuge')], list(check.ICONS))


class Steps(unittest.TestCase):
    def test_S20606_every_step_passes(self):
        self.assertEqual([], check.steps('cpu', card(*[text('31%', fs=s) for s in (12, 14, 20, 28, 40)])))

    def test_S20606_a_least_form_under_caption(self):
        wide = text('Reading', x=4, w=30, fs=9)
        self.assertEqual([], check.steps('cpu', card(wide, w=40.0, h=20.0)))
        self.assertEqual(STEP, whats(check.steps('cpu', card(wide, w=100.0, h=60.0))))  # Caption fits there
        for between in (8.5, 10, 11):  # 12 or 9, nothing between and nothing under
            self.assertEqual(STEP, whats(check.steps('cpu', card(dict(wide, fs=between), w=40.0, h=20.0))))
        self.assertEqual([], check.steps('airAlder', card(text('Low', fs=68)), one_fact=True))

    def test_S21481_a_clock_on_no_card_is_fitted_to_its_box(self):
        time = card(text('10:42', fs=57, fx=57), text('AM', x=120, fs=24))
        self.assertEqual([], check.judge('clock', time, bare=True))
        self.assertEqual(STEP, whats(check.judge('clock', time)))
        self.assertEqual(STEP, whats(check.judge('cpu', time, bare=True)))
        self.assertEqual(STEP, whats(check.judge('clock', card(text('10:42', fs=57.5)), bare=True)))
        self.assertEqual(STEP, whats(check.judge('clock', card(text('10:42', fs=11)), bare=True)))

    def test_S20606_off_a_step(self):
        found = check.steps('cpu', card(text('31%', fs=17.3, set=14), text('CPU', fs=12)))
        self.assertEqual(STEP, whats(found))
        self.assertEqual('17.3 "31%" (set at 14)', found[0]['value'])
        self.assertEqual(STEP, whats(check.steps('cpu', card(text('31 %', fs=13, fx=28)))))

    def test_S20606_the_edge_of_a_step(self):
        self.assertEqual([], check.steps('cpu', card(text('31%', fs=14.2))))
        self.assertEqual(STEP, whats(check.steps('cpu', card(text('31%', fs=14.3)))))

    def test_S20606_a_hero_step_is_a_faces(self):
        self.assertEqual([], check.steps('clock', card(text('10:42', fs=96))))
        self.assertIn('Hero', said(check.steps('cpu', card(text('31%', fs=96))))[0])
        self.assertEqual(STEP, whats(check.steps('clock', card(text('10:42', fs=110)))))

    def test_S20606_the_title_bar_is_judged_too_and_a_mark_is_not(self):
        c = card(text('31%'), title='CPU')
        c.drawn[-1]['fs'] = 15.0
        self.assertEqual(STEP, whats(check.steps('cpu', c)))
        mark = glyph('E7BA', fs=11)
        self.assertEqual([], check.icons('cpu', card(mark, text('31%', y=60), marks=[mark])))


class Icons(unittest.TestCase):
    def test_S20606_on_a_step(self):
        self.assertEqual([], check.icons('cpu', card(glyph('E950'), text('CPU', x=36))))
        self.assertEqual([], check.icons('icon', card(glyph('E950', fs=77))))
        self.assertEqual(['a glyph off the icon steps'], said(check.icons('cpu', card(glyph('E950', fs=20.3), text('CPU', fs=20)))))

    def test_S20606_the_largest_thing(self):
        self.assertEqual(ICON, whats(check.icons('cpu', card(glyph('E950', fs=48), text('CPU', x=70)))))
        self.assertEqual([('icon', 'warning')], whats(check.icons('power', card(glyph('E7E8', fs=48), text('Off', x=70), button=True))))
        self.assertEqual([('icon', 'warning')], whats(check.icons('music', card(glyph('E768', fs=48, btn=True), text('Song', x=70)))))
        # Alone it is no filler, and beside a larger plot not the largest.
        self.assertEqual([], check.icons('cpu', card(glyph('E950', fs=48))))
        plot = {'x': 0, 'y': 50, 'w': 200, 'h': 50}
        self.assertEqual([], check.icons('cpu', card(glyph('E950', fs=48), text('CPU', x=70), plots=[plot])))

    def test_S20606_a_glyph_beside_a_type_step_is_the_designs(self):
        self.assertEqual([], check.icons('weatherNow', card(glyph('E706', fs=48), text('18°', x=70, w=60, fs=40))))
        self.assertEqual([], check.icons('weatherNow', card(glyph('E706', fs=48), text('18° and sunny', x=70, w=120, fs=28))))

    def test_S20606_an_items_picture_and_its_text(self):
        rows = [{'t': 'ItemView', 'g': 0, 'x': 0.0, 'y': n * 60.0, 'w': 200.0, 'h': 60.0} for n in (0, 1)]
        lines = [text('Ada Byron', x=60, y=10, h=20), text('ada@example.com', x=60, y=30, h=16, fs=12)]
        lead = lambda side: {'x': 12.0, 'y': 10.0, 'w': side, 'h': side}
        self.assertEqual([], check.icons('contacts', card(*lines, items=rows, leads=[lead(36.0)], h=120.0)))
        self.assertEqual([('icon', 'warning')], whats(check.icons('contacts', card(*lines, items=rows, leads=[lead(40.0)], h=120.0))))
        self.assertEqual([], check.icons('fence', card(*lines, items=rows, leads=[lead(40.0)], h=120.0)))

    def test_S20606_grows_more_than_the_text(self):
        little = card(glyph('E950'), text('31%'), w=100.0)
        self.assertEqual([], check.growth('cpu', [little, card(glyph('E950'), text('31%', fs=28), w=300.0)]))
        found = check.growth('cpu', [little, card(glyph('E950', fs=48), text('31%', fs=28), w=300.0)])
        self.assertEqual([(1, 'icon')], [(n, f['rule']) for n, f in found])
        self.assertEqual('16 to 48, the text 14 to 28, from 100x100', found[0][1]['value'])
        # The note in a cover's place is the cover's.
        cover = lambda fs, w: card(glyph('E950', fs=fs), text('Go', x=70), w=w, pictures=[{'x': 12, 'y': 12, 'w': fs * 2, 'h': fs * 2}])
        self.assertEqual([], check.growth('music', [cover(16, 100.0), cover(32, 300.0)]))
        # A box that is not larger on both axes says nothing.
        self.assertEqual([], check.growth('cpu', [little, card(glyph('E950', fs=48), text('31%', fs=28), w=300.0, h=60.0)]))


class Inflate(unittest.TestCase):
    natural = staticmethod(lambda *more: card(text('31%', fs=20), *more, tier='natural'))

    def test_S20606_one_step_with_something_new(self):
        big = card(text('31%', fs=28), text('Chrome', y=70), w=400.0, h=400.0)
        self.assertEqual([], check.inflated([self.natural(), big]))

    def test_S20606_more_than_a_step(self):
        # With something new it is the form's own step; with nothing it is inflated, but for a face and one fact alone.
        self.assertEqual([], check.inflated([self.natural(), card(text('31%', fs=40), text('Chrome', y=70), w=400.0, h=400.0)]))
        big = card(text('31%', fs=40), w=400.0, h=400.0)
        self.assertEqual(['shows nothing the natural size does not, only larger'], said(check.over('cpu', [self.natural(), big])))
        self.assertEqual([], check.over('clock', [self.natural(), big]))
        self.assertEqual([], check.over('airAlder', [self.natural(), big], one_fact=True))

    def test_S20606_which_kinds_are_one_fact(self):
        self.assertTrue(check.one_fact({'id': 'airAlder', 'metric': True}))
        self.assertFalse(check.one_fact({'id': 'sun', 'metric': False}))
        self.assertFalse(check.one_fact({'id': 'rainNextHour', 'metric': True}))

    def test_S20606_only_larger(self):
        self.assertEqual(['shows nothing the natural size does not, only larger'],
                         said(check.inflated([self.natural(), card(text('31%', fs=40), w=400.0, h=400.0)])))
        self.assertEqual([], check.inflated([self.natural(), card(text('31%', fs=28), w=400.0, h=400.0)]))
        self.assertEqual([], check.inflated([self.natural(), card(text('31%', fs=20), w=400.0, h=400.0)]))
        self.assertEqual([], check.inflated([self.natural(), card(text('31%', fs=28), w=400.0, h=400.0, plots=[{'x': 0, 'y': 200, 'w': 400, 'h': 200}])]))
        grown = card(text('31%', fs=20), glyph('E950', fs=48), w=400.0, h=400.0)
        self.assertEqual(1, len(check.inflated([self.natural(glyph('E950')), grown])))
        # Only the large boxes are asked.
        self.assertEqual([], check.inflated([self.natural(), card(text('31%', fs=40), w=300.0, h=300.0)]))


def line(w, left=12.0, end=12.0, **k):
    """A card of a name at its left and a figure at its right, over a wide text."""
    return card(text('CPU', x=left), text('31%', x=w - end - 30, w=30), w=w, **k)


class Sides(unittest.TestCase):
    def test_S20606_a_row_starts_with_its_stripe_and_ends_with_its_button(self):
        ink = np.zeros((100, 200), bool)
        ink[15:40, 12:15] = True
        row = lambda **k: check.Card(card(text('Standup', x=22), text('Join', x=157, w=22), {'t': 'Button', 'x': 148.0, 'y': 16.0, 'w': 40.0, 'h': 24.0}, **k).card, ink, 1.0)
        self.assertEqual((12.0, 22.0), row().left(row().body[0]))
        self.assertEqual(12.0, row().right(row().body[1])[0])
        # Over a graph the picture shows the graph's ink, not the row's.
        self.assertEqual((22.0, 22.0), row(plots=[{'x': 0, 'y': 0, 'w': 200, 'h': 100}]).left(row().body[0]))

    def test_S20606_two_widths_may_agree_by_chance(self):
        at = lambda w, x: card(text('Windows Sonic', x=x, w=83.0), w=w)
        self.assertEqual([], check.sides([at(160.0, 52.0), at(120.0, 12.0), at(240.0, 52.0)]))

    def test_S20606_equal_sides(self):
        self.assertEqual([], check.sides([line(200.0), line(300.0)]))
        self.assertEqual([], check.sides([line(200.0, end=13.0), line(300.0, end=13.0)]))

    def test_S20606_unequal_sides(self):
        found = check.sides([line(200.0, end=16.0), line(300.0, end=16.0)])
        self.assertEqual([0, 1], [n for n, _ in found])
        self.assertEqual('12 left, 16 right', found[0][1]['value'])

    def test_S20606_what_is_not_seen_right_aligned_is_not_judged(self):
        self.assertEqual([], check.sides([line(200.0, end=16.0)]))
        # A text beside its name ends anywhere.
        beside = lambda w: card(text('CPU'), text('31%', x=60, w=30), w=w)
        self.assertEqual([], check.sides([beside(120.0), beside(300.0)]))
        self.assertEqual([], check.sides([line(200.0, end=16.0, messages=[{'x': 0}]), line(300.0)]))

    def test_S20606_a_text_that_only_happens_to_end_there(self):
        # Cut in the narrow box, whole in the wide one and by chance as far from the edge; or far from any edge.
        chance = lambda w, **k: card(text('Send the invoice', w=w - 28, **k), w=w)
        self.assertEqual([], check.sides([chance(200.0, kept=9), chance(240.0)]))
        # Or drawn larger in the wider box.
        self.assertEqual([], check.sides([card(text('Energy saver', w=154.0)), card(text('Energy saver', w=254.0, fs=20), w=300.0)]))
        self.assertEqual([], check.sides([line(400.0, end=120.0), line(800.0, end=120.0)]))

    def test_S20606_a_side_bearing_is_no_padding(self):
        bearing = lambda w: card(text('CPU', ink={'x': 14.5, 'y': 22, 'w': 30, 'h': 10}), text('31%', x=w - 42, w=30), w=w)
        self.assertEqual([], check.sides([bearing(200.0), bearing(300.0)]))

    def test_S20606_the_bodys_edge_is_the_titles(self):
        self.assertEqual([], check.sides([card(text('31%', y=50), title='CPU')]))
        self.assertEqual(["the body off the title's edge"], said(check.sides([card(text('31%', y=50, x=16.0), title='CPU')])))
        # A plot runs edge to edge, its labels with it; a centred figure is the flip rule's.
        plot = {'x': 0, 'y': 40, 'w': 200, 'h': 60}
        self.assertEqual([], check.sides([card(text('100', x=2, y=50), title='CPU', plots=[plot])]))
        self.assertEqual([], check.sides([card(text('31%', x=80, y=50), title='CPU')]))

    def rows(self, w=200.0, lead=12.0, end=12.0, fill=False, title='Tasks', **k):
        items = [dict({'t': 'RowBlock', 'g': 1, 'x': 0.0, 'y': 30.0 + n * 30, 'w': w, 'h': 30.0}, **({'fill': True} if fill else {})) for n in (0, 1)]
        held = [p for n, (what, long) in enumerate((('Call', 30), ('Write', 50)))
                for p in (text(what, x=lead, y=35 + n * 30, h=20), text(f'in {n} days', x=w - end - long, w=long, y=35 + n * 30, h=20))]
        return card(*held, items=items, title=title, w=w, **k)

    def test_S20606_a_lists_rows(self):
        self.assertEqual([], check.sides([self.rows()]))
        self.assertEqual(["a row's content not as far from the left as from the right"], said(check.sides([self.rows(end=8.0)])))
        self.assertEqual(["a row's content off the title's edge"], said(check.sides([self.rows(lead=16.0, end=16.0)])))

    def test_S20606_pictures_alone_in_the_middle_of_a_narrow_list(self):
        items = [{'t': 'ItemView', 'g': 1, 'x': 0.0, 'y': 30.0 + n * 40, 'w': 60.0, 'h': 40.0} for n in (0, 1)]
        leads = [{'x': 18.0, 'y': 38.0 + n * 40, 'w': 24.0, 'h': 24.0} for n in (0, 1)]
        self.assertEqual([], check.sides([card(items=items, leads=leads, title='Contacts', w=60.0, h=160.0)]))

    def test_S20606_a_card_with_no_ground(self):
        self.assertEqual([], check.sides([self.rows(lead=0.0, end=0.0, title_x=0.0)], bare=True))
        self.assertEqual({"a row's content off the left edge of a card with no ground", "a row's content off the right edge of a card with no ground",
                          'the title off the left edge of a card with no ground'}, set(said(check.sides([self.rows()], bare=True))))
        # Rows on a ground of their own: their ground is the edge.
        self.assertEqual([], check.sides([self.rows(fill=True, title_x=0.0)], bare=True))


class Flip(unittest.TestCase):
    left = staticmethod(lambda **k: card(text('31%'), **k))
    middle = staticmethod(lambda w=200.0, **k: card(*(text(t, x=w / 2 - 20, y=y) for t, y in (('31%', 10), ('Chrome', 40), ('4 of 16 GB', 70))), w=w, **k))

    def test_S20606_one_alignment(self):
        self.assertEqual([], check.flips([self.left(tier='natural'), self.left(w=300.0)]))
        self.assertEqual([], check.flips([self.middle(), self.middle(w=300.0)]))

    def test_S20606_another_than_at_natural(self):
        found = check.flips([self.left(tier='natural'), self.middle(w=300.0), self.middle(w=400.0)])
        self.assertEqual([1, 2], [n for n, _ in found])
        self.assertIn('at natural', found[0][1]['value'])

    def test_S20606_one_object_alone_stands_in_the_middle(self):
        one = card(text('31%', x=80, fs=28), text('CPU', x=80, y=60))
        self.assertEqual([], check.flips([self.left(tier='natural', w=300.0), one]))

    def test_S20606_the_smallest_forms_and_a_full_line_say_nothing(self):
        self.assertEqual([], check.flips([self.left(tier='natural'), self.middle(w=50.0), self.middle(w=90.0), self.middle(w=300.0, h=30.0)]))
        self.assertEqual([], check.flips([self.middle(tier='natural'), card(text('31%', w=176.0))]))


class Echo(unittest.TestCase):
    def test_S20606_the_body_says_something_else(self):
        self.assertEqual([], check.echo(card(text('31%', y=50), title='CPU')))
        self.assertEqual([], check.echo(card(text('CPU', y=50))))

    def test_S20606_the_titles_words_again(self):
        self.assertEqual([('echo', 'fault')], whats(check.echo(card(text('cpu', y=50), title='CPU'))))
        self.assertEqual([('echo', 'fault')], whats(check.echo(card(text('CPU 31%', y=50), title='CPU'))))
        self.assertEqual([('echo', 'fault')], whats(check.echo(card(text('The Recycle Bin is empty', y=50), title='Recycle Bin'))))
        self.assertEqual([], check.echo(card(text('Sun at noon', y=50), title='Sun')))  # another fact's name
        self.assertEqual([], check.echo(card(text('No tasks', y=50), title='Tasks', messages=[{'x': 0}])))
        items = [{'t': 'RowBlock', 'g': 1, 'x': 0.0, 'y': 30.0 + n * 30, 'w': 200.0, 'h': 30.0} for n in (0, 1)]
        self.assertEqual([], check.echo(card(text('Tasks for May', y=35), items=items, title='Tasks')))


class Heads(unittest.TestCase):
    def test_S20606_where_the_title_bar_gives_way(self):
        cards = [card(text('31%', y=50), title='CPU', tier='natural'), card(text('31%'), w=60.0, h=60.0), card(text('31%'), w=20.0, h=20.0)]
        self.assertEqual({'natural': True, 'without': '20x20, 60x60'}, check.head_of(cards))
        self.assertEqual({'natural': False, 'without': 'every box'}, check.head_of(cards[1:]))

    def test_S20606_the_table_tells_a_fault_and_the_title_bars(self):
        row = {'kind': 'cpu', 'style': 'a|b', 'state': 'sample', 'theme': 'dark'}
        out = check.table([dict(row, box=b, **cardfacts.finding('echo', 'again', 'CPU')) for b in ('60x60', '80x80')], [dict(row, natural=True, without='none')])
        self.assertIn('| fault | cpu | a\\|b | sample | dark | echo | again | 60x60 (CPU); 80x80 (CPU) |', out)
        self.assertIn('| yes | none |', out)


if __name__ == '__main__':
    unittest.main()
