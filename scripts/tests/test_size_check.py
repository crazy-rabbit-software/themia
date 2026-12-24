"""[S-20606] The size check's rules on made-up cards and pictures (scripts/size-check.py, scripts/sizing.py, scripts/ink.py).
usage: python -m unittest discover -s scripts/tests"""
import importlib.util
import os
import sys
import unittest

import numpy as np

SCRIPTS = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, SCRIPTS)

import cardfacts  # noqa: E402
import ink  # noqa: E402
import sizing  # noqa: E402

spec = importlib.util.spec_from_file_location('size_check', os.path.join(SCRIPTS, 'size-check.py'))
check = importlib.util.module_from_spec(spec)
spec.loader.exec_module(check)


def text(words, x=20.0, y=20.0, w=40.0, h=14.0, fs=14.0, **k):
    return dict({'t': 'TextBlock', 'x': x, 'y': y, 'w': w, 'h': h, 'tx': words, 'fs': fs}, **k)


def glyph(code, x=20.0, y=20.0, w=16.0, h=16.0, fs=16.0, **k):
    return dict({'t': 'TextBlock', 'x': x, 'y': y, 'w': w, 'h': h, 'gl': code, 'fs': fs}, **k)


def card(*texts, w=100.0, h=60.0, tier=None, **k):
    return dict({'tier': tier or f'{w:.0f}x{h:.0f}', 'x': 0.0, 'y': 0.0, 'w': w, 'h': h, 'items': [], 'ink': list(texts), 'texts': []}, **k)


def rows(n, whole=30.0, h=100.0, w=200.0):
    items = []
    for i in range(n):
        shown = min(whole, h - i * whole)
        items.append(dict({'t': 'RowBlock', 'g': 0, 'x': 0.0, 'y': i * whole, 'w': w, 'h': shown}, **({'cut': True, 'fw': w, 'fh': whole} if shown < whole else {})))
    return items


def rules(found):
    return [f['rule'] for f in found]


class Insets(unittest.TestCase):
    def test_S20603_the_inset_follows_the_side(self):
        self.assertEqual([2, 2, 5, 12, 12], [round(sizing.inset_at(n), 6) for n in (10, 20, 30, 60, 800)])
        self.assertEqual([2, 6, 12, 12], [sizing.centred_inset_at(n) for n in (20, 60, 120, 800)])

    def test_S20604_an_item_alone_is_its_card_unless_it_leaves_room(self):
        whole = {'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 100, 'h': 60}
        self.assertIs(whole, sizing.lone(card(items=[whole])))
        self.assertIsNone(sizing.lone(card(items=[dict(whole, h=30)])))
        scaled = {'x': 0, 'y': 0, 'w': 798.2, 'h': 798.2, 'fw': 799.0, 'fh': 798.2, 'cut': True}
        self.assertIs(scaled, sizing.lone(card(items=[scaled], w=800.0, h=800.0)))
        self.assertIsNone(sizing.lone(card(items=[whole, whole])))

    def test_S14810_a_sliver_is_under_a_third(self):
        self.assertIsNone(sizing.sliver({'w': 100, 'h': 10, 'fh': 30, 'fw': 100, 'cut': True}))
        self.assertAlmostEqual(0.2, sizing.sliver({'w': 100, 'h': 6, 'fh': 30, 'fw': 100, 'cut': True}))
        self.assertIsNone(sizing.sliver({'w': 100, 'h': 6}))


class OneCard(unittest.TestCase):
    def test_S20606_a_clean_card_has_no_finding(self):
        self.assertEqual([], check.judge(card(text('CPU 31%', x=12, y=23, w=76))))

    def test_S20606_blank(self):
        self.assertEqual(['blank'], rules(check.judge(card())))
        self.assertEqual(['blank'], rules(check.judge(card(text('CPU')), ink=0.0)))
        self.assertEqual([], check.blank(card(pictures=[{'x': 0, 'y': 0, 'w': 100, 'h': 60}]), ink=0.4))

    def test_S20606_an_ellipsis_or_a_button_alone(self):
        self.assertIn('an ellipsis', check.blank(card(text('Folder', kept=0)))[0]['what'])
        button = {'t': 'Button', 'x': 10, 'y': 10, 'w': 40, 'h': 40}
        self.assertIn('a button', check.blank(card(button, glyph('E768')))[0]['what'])
        self.assertEqual([], check.blank(card(button, glyph('E768'), text('Song', x=60))))

    def test_S20606_no_word_where_there_is_room_warns(self):
        found = check.blank(card(glyph('E950')))
        self.assertEqual(check.WARNING, found[0]['level'])
        self.assertEqual([], check.blank(card(glyph('E950')), natural_says=False))
        self.assertEqual([], check.blank(card(glyph('E950'), w=60.0)))

    def test_S20606_letters_hidden_are_cut(self):
        found = check.cuts(card(text('10:42', hid=[0, 0, 4, 0])))
        self.assertEqual([('cut', '4.0 at its right')], [(f['rule'], f['value']) for f in found])
        self.assertEqual([], check.cuts(card(text('10:42', hid=[0.5, 0, 0.5, 0]))))
        self.assertEqual([], check.cuts(card(glyph('E701', hid=[0, 0, 0, 1.9]))))
        self.assertEqual(['cut'], rules(check.cuts(card(glyph('E701', hid=[0, 0, 0, 6])))))
        self.assertIn('no ellipsis', check.cuts(card(text('Wednesday', need=[60, 40])))[0]['what'])

    def test_S14810_what_the_last_item_cuts_is_the_lists(self):
        items = rows(4)
        last = text('Fourth', x=12, y=92, hid=[0, 0, 0, 6])
        self.assertEqual([], check.cuts(card(last, items=items, w=200.0, h=100.0)))
        self.assertEqual(1, len(check.cuts(card(dict(last, hid=[0, 0, 6, 0]), items=items, w=200.0, h=100.0))))

    def test_S20606_an_item_larger_than_its_card_is_no_cut_row(self):
        item = {'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 200, 'h': 20, 'fw': 200, 'fh': 26, 'cut': True}
        found = check.cuts(card(text('10:42 AM', x=44, y=0, w=108, h=20, hid=[0, 2.8, 0, 2.7]), items=[item], w=200.0, h=20.0))
        self.assertEqual(['"10:42 AM" cut flat'], [f['what'] for f in found])

    def test_S20606_marks_and_texts_over_one_another(self):
        mark = {'x': 20, 'y': 20, 'w': 16, 'h': 16}
        self.assertIn('problem mark', check.cuts(card(glyph('E7BA'), text('31%'), marks=[mark]))[0]['what'])
        self.assertIn('two texts', check.cuts(card(text('CPU'), text('31%', x=30)))[0]['what'])

    def test_S20603_inside_the_inset(self):
        self.assertEqual(['content inside the inset at the left'], [f['what'] for f in check.insets(card(text('CPU', x=4, y=23, w=76)))])
        # In a small card the inset is small, and a few parts in its middle keep a tenth of the side.
        self.assertEqual([], check.insets(card(text('31', x=3, y=4, w=14, h=12), w=20.0, h=20.0)))
        self.assertEqual([], check.insets(card(text('CPU 31%', x=8, y=23, w=80), w=96.0)))
        # From 100 wide the inset is 12, in one line of 20 high 4 (DESIGN-RULES D6, the finals' boxes).
        self.assertEqual(2, len(check.insets(card(text('CPU 31%', x=8, y=23, w=84), h=80.0))))
        self.assertEqual([], check.insets(card(text('CPU 31%', x=6, y=3, w=120), w=132.0, h=20.0)))
        self.assertEqual([], check.insets(card(text('Rain at 3 PM', x=8, y=8, w=100, h=30), w=120.0, h=50.0)))

    def test_S20603_a_graph_and_a_bar_on_the_foot_run_edge_to_edge(self):
        curve = [{'t': t, 'x': 0.0, 'y': 60.0, 'w': 200.0, 'h': 40.0} for t in ('Path', 'Line')]
        bar = {'t': 'Rectangle', 'x': 0.0, 'y': 96.0, 'w': 120.0, 'h': 4.0}
        dot = {'t': 'Ellipse', 'x': 0.0, 'y': 70.0, 'w': 8.0, 'h': 8.0}
        head = text('CPU 31%', x=12, y=12, w=80)
        self.assertEqual([{'x': 0.0, 'y': 60.0, 'w': 200.0, 'h': 40.0}], cardfacts.graphs(card(head, *curve, w=200.0, h=100.0)))
        self.assertEqual([], check.insets(card(head, dot, bar, *curve, w=200.0, h=100.0)))
        # One line is a stroke, not a graph; a track beside its words keeps the inset, unless its box is wider than what it paints.
        self.assertEqual([], cardfacts.graphs(card(head, curve[1], w=200.0, h=100.0)))
        track = card(head, {'t': 'Rectangle', 'x': 150.0, 'y': 40.0, 'w': 50.0, 'h': 20.0}, w=200.0, h=100.0)
        self.assertEqual(['a drawing inside the inset at the right'], [f['what'] for f in check.insets(track)])
        self.assertEqual([], check.insets(track, bands=(12, 12, 12, 12)))

    def test_S20606_buttons_alone(self):
        play = {'t': 'Button', 'x': 16.0, 'y': 16.0, 'w': 28.0, 'h': 28.0}
        at = lambda **k: [f['what'] for f in check.blank(card(glyph('E768', x=22, y=22), play, w=60.0, h=60.0), **k)]
        self.assertEqual(['a button is the only thing'], at())
        self.assertEqual([], at(natural_button=True))  # the user's own set of parts
        self.assertEqual([], check.blank(card(glyph('E768', x=12, y=2), dict(play, x=10.0, y=0.0, w=20.0, h=20.0), w=40.0, h=20.0)))

    def test_S20606_what_runs_edge_to_edge_is_no_inset(self):
        label = text('0', x=1, y=40)
        self.assertEqual([], check.insets(card(label, plots=[{'x': 0, 'y': 30, 'w': 100, 'h': 30}])))
        self.assertEqual([], check.insets(card(label, pictures=[{'x': 0, 'y': 0, 'w': 100, 'h': 60}])))
        self.assertEqual([], check.insets(card(text('Row', x=12, y=2), items=rows(4), w=200.0, h=100.0)))
        # A reading over its graph stands in its own box.
        over = {'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 100, 'h': 50}
        self.assertEqual([], check.insets(card(text('31%', x=30, y=6, w=40, h=38), items=[over], h=100.0, plots=[{'x': 0, 'y': 50, 'w': 100, 'h': 50}])))
        # The reading over a graph behind it keeps its inset.
        whole = {'t': 'ItemView', 'g': 0, 'x': 0, 'y': 0, 'w': 100, 'h': 60}
        self.assertTrue(check.insets(card(label, items=[whole], plots=[{'x': 0, 'y': 0, 'w': 100, 'h': 60}])))

    def test_S20606_small_and_stub(self):
        self.assertEqual(['small'], rules(check.small(card(text('CPU', fs=7)))))
        self.assertEqual([check.WARNING], [f['level'] for f in check.small(card(text('CPU', fs=8.6)))])
        self.assertEqual(['small'], rules(check.small(card(glyph('E950', fs=11)))))
        self.assertEqual([], check.small(card(text('CPU', fs=9.0), glyph('E950', fs=12))))
        self.assertEqual(['stub'], rules(check.stubs(card(text('Northern Line', kept=4)))))
        self.assertEqual([], check.stubs(card(text('Northern Line', kept=5))))


    def test_S20606_english_sets_a_sign_to_its_figure(self):
        self.assertEqual([], check.signs(card(text('18%'), text('9°'), text('9 °C'))))
        self.assertEqual(['"18 %", "9 °"'], [f['value'] for f in check.signs(card(text('18 %'), text('9 °')))])

    def test_S20606_three_figures_at_20_wide_and_a_glyph_for_a_figure_are_right(self):
        self.assertEqual([], check.judge(card(text('100', x=1.6, y=3, w=16.8, h=14, fs=9), w=20.0, h=20.0)))
        self.assertEqual([], check.judge(card(glyph('E839', x=2, y=2), w=20.0, h=20.0)))


class Messages(unittest.TestCase):
    HEAD = {'x': 0, 'y': 0, 'w': 100, 'h': 30, 'tx': 'Mixer'}

    def at(self, says, w, h, head=False):
        message = dict({'form': 'stack', 'glyph': {}}, **({'says': says, 'sentence': {}} if says else {}))
        return card(messages=[message], w=float(w), h=float(h), **({'head': self.HEAD} if head else {}))

    def told(self, *cards):
        return [(cards[n]['tier'], f['what'], f['level']) for n, f in check.message_growth(list(cards))]

    def test_S20606_where_the_title_bar_arrives_a_message_may_be_a_rung_shorter(self):
        whole, less, least = 'No output device', 'No output', 'None'
        small, bar = self.at(whole, 60, 60), self.at(less, 110, 60, head=True)
        self.assertEqual([], self.told(small, bar, self.at(whole, 200, 100, head=True)))
        # The next larger box has the whole wording back.
        self.assertEqual([('200x100', 'the message says it in fewer words', check.WARNING)],
                         self.told(small, bar, self.at(less, 200, 100, head=True)))
        self.assertEqual([('110x60', 'the message says it in fewer words', check.WARNING)], self.told(small, self.at(less, 110, 60)))
        self.assertEqual(['110x60'], [box for box, _, _ in self.told(small, self.at(least, 110, 60, head=True), self.at(less, 20, 100))])

    def test_S20606_the_name_before_a_message_is_the_title_bars_word(self):
        self.assertEqual([], self.told(self.at('Mixer: No output', 60, 60), self.at('No output', 110, 60, head=True), self.at('No output', 200, 100, head=True)))

    def test_S20606_a_mark_alone_never_follows_words(self):
        self.assertEqual([('110x60', 'a mark alone where a smaller box says it in words', check.FAULT)],
                         self.told(self.at('No output', 60, 60), self.at(None, 110, 60, head=True)))
        self.assertEqual([], self.told(self.at(None, 20, 20), self.at('No output', 60, 60)))


class Growing(unittest.TestCase):
    def grown(self, *cards):
        return [(cards[n]['tier'], f['what'], f['level']) for n, f in check.growth(list(cards))]

    def test_S20605_a_text_of_two_lines_does_not_prove_its_words_shown(self):
        large = card(text('Send the invoice', kept=9), w=200.0)
        self.assertEqual([('200x60', 'cuts "Send the invoice", whole in a smaller box', check.FAULT)],
                         self.grown(card(text('Send the invoice', h=20)), large))
        self.assertEqual([], self.grown(card(text('Send the invoice', h=40)), large))

    def test_S20606_the_words_under_a_figure_are_said_with_it(self):
        small = card(text('78%', y=10, h=28, fs=20), text('charge', y=38, h=16, fs=12, ink={'x': 20.0, 'y': 43.0, 'w': 38.0, 'h': 9.0}), w=60.0)
        self.assertEqual([('100x60', 'says "charge" in fewer words', check.WARNING)], self.grown(small, card(text('left, 78%', fs=20))))
        self.assertEqual([('100x60', 'loses "charge"', check.FAULT)], self.grown(small, card(text('41m left'), text('78', y=40)))[:1])

    def test_S20602_a_shape_on_a_scale_s_line_is_the_graph_s(self):
        rain = lambda **k: card(text('Now'), {'t': 'Rectangle', 'x': 70.0, 'y': 20.0, 'w': 28.0, 'h': 20.0}, **k)
        self.assertEqual(1, len(check.insets(rain())))
        self.assertEqual([], check.insets(card(*rain()['ink'], {'t': 'Rectangle', 'x': 0.0, 'y': 40.0, 'w': 100.0, 'h': 1.0})))

    def test_S20602_a_larger_card_keeps_what_the_smaller_shows(self):
        small = card(text('CPU'), text('31%', y=40), w=60.0)
        self.assertEqual([], self.grown(small, card(text('CPU 31%'), w=100.0)))
        self.assertEqual([('100x60', 'loses "CPU"', check.FAULT)], self.grown(small, card(text('31%'), w=100.0)))
        self.assertEqual([], self.grown(small, card(text('31%'), w=100.0, h=40.0)))  # lower: neither holds the other

    def test_S20602_another_setting_of_the_same_words_loses_nothing(self):
        self.assertEqual([], self.grown(card(text('10\n42'), w=20.0), card(text('10:42 AM'), w=100.0)))

    def test_S20602_a_small_forms_own_words_warn(self):
        found = self.grown(card(text('3 events'), w=60.0), card(text('Standup'), w=100.0, tier='natural'))
        self.assertEqual([check.WARNING], [level for _, _, level in found])

    def test_S20602_whole_in_the_smaller_cut_in_the_larger(self):
        found = self.grown(card(text('3.41 GHz'), w=60.0), card(text('3.41 GHz', kept=5), w=100.0))
        self.assertEqual(['cuts "3.41 GHz", whole in a smaller box'], [what for _, what, _ in found])

    def test_S20602_one_fact_is_lost_once(self):
        found = self.grown(card(text('18m'), w=40.0, h=40.0), card(text('in 18m'), w=80.0, h=60.0), card(text('Lunch'), w=100.0, h=80.0))
        self.assertEqual(['loses "in 18m"'], [what for tier, what, _ in found if tier == '100x80'])

    def test_S20602_a_name_and_a_long_name(self):
        head = {'x': 0, 'y': 0, 'w': 200, 'h': 30, 'tx': 'Air quality'}
        found = self.grown(card(text('Air quality'), w=80.0), card(text('Air is fair'), w=200.0), card(text('Fair'), w=200.0, h=100.0, head=head))
        self.assertNotIn(check.FAULT, [level for tier, _, level in found if tier == '200x60'])
        for name, faults in (('N' * 30, 1), ('N' * 33, 0)):
            found = self.grown(card(text(name), w=120.0), card(text(name, kept=20), w=200.0))
            self.assertEqual(faults, len(found), found)

    def test_S20602_a_dial_the_facts_do_not_describe_warns(self):
        found = self.grown(card(text('10:42'), w=40.0, h=20.0), card(w=60.0, h=60.0, items=[{'t': 'Border', 'g': 0, 'x': 0, 'y': 0, 'w': 60, 'h': 60}]))
        self.assertEqual([check.WARNING], [level for _, _, level in found])

    def test_S20602_a_list_in_place_of_a_headline_warns_of_its_words_alone(self):
        found = self.grown(card(text('2 events', fs=20), glyph('E787', y=40), w=60.0), card(text('events 2'), w=200.0, tier='natural', h=60.0),
                           card(text('Standup', y=5), items=rows(3, h=90.0), w=200.0, h=90.0))
        self.assertEqual({"leaves out a small form's own words"}, {what for tier, what, _ in found if tier == '200x90'})
        self.assertEqual({check.WARNING}, {level for tier, _, level in found if tier == '200x90'})

    def test_S20606_a_line_is_a_rung_shorter_where_the_title_bar_arrives(self):
        small, head = card(text('4 left today'), w=60.0), {'x': 0, 'y': 0, 'w': 110, 'h': 30, 'tx': 'Tasks'}
        self.assertEqual([('110x60', 'says "4 left today" in fewer words', check.WARNING)], self.grown(small, card(text('4 left'), w=110.0)))
        self.assertEqual([], self.grown(small, card(text('4 left'), w=110.0, head=head)))
        self.assertEqual([('110x60', 'loses "4 left today"', check.FAULT)], self.grown(small, card(text('4'), w=110.0, head=head)))

    def test_S21092_the_cover_or_the_title_says_what_is_playing(self):
        cover = [{'x': 2, 'y': 2, 'w': 16, 'h': 16}]
        music = lambda *cards, kind='music': [f['what'] for _, f in check.growth(list(cards), kind)]
        small, line = card(w=20.0, h=20.0, pictures=cover), card(text('Northern Lights'), w=100.0, h=20.0)
        self.assertEqual([], music(small, line))
        self.assertEqual(['loses the picture'], music(small, line, kind='photo'))
        self.assertEqual([], music(card(text('Northern Lights'), w=80.0, h=20.0), card(w=80.0, h=60.0, pictures=cover)))
        self.assertEqual(['loses "Northern Lights"'], music(card(text('Northern Lights'), w=80.0, h=20.0), card(w=200.0, h=100.0, pictures=cover)))
        # A least form with both loses the cover like any other box.
        self.assertEqual(['loses the picture'], music(card(text('Northern Lights'), w=190.0, h=20.0, pictures=cover), card(text('Northern Lights'), w=200.0)))

    def test_S14810_a_line_the_edge_cuts_with_its_row_is_not_cut(self):
        items = rows(4)
        last = text('Standup', x=12, y=92, hid=[0, 0, 0, 6])
        self.assertEqual([], [f for f in self.grown(card(text('Standup'), w=60.0), card(last, items=items, w=200.0, h=100.0)) if 'cuts' in f[1]])

    def test_S20602_plots_items_and_the_value(self):
        plot = [{'x': 0, 'y': 30, 'w': 60, 'h': 30}]
        self.assertIn('loses the plot', [what for _, what, _ in self.grown(card(text('1'), w=60.0, plots=plot), card(text('1')))])
        few = card(items=rows(2, h=60.0), h=60.0, w=200.0)
        many = card(items=rows(3, h=90.0), h=90.0, w=180.0)
        self.assertEqual([], self.grown(few, many))
        self.assertIn('shows fewer whole items', [w for _, w, _ in self.grown(many, card(items=rows(2, h=60.0), h=100.0, w=200.0))])
        self.assertIn('draws its largest text smaller', [w for _, w, _ in self.grown(card(text('1', fs=30), w=60.0), card(text('1', fs=20)))])


class Pixels(unittest.TestCase):
    def picture(self, w=100, h=60):
        p = np.zeros((h, w, 4), dtype=np.uint8)
        p[..., :3], p[..., 3] = 30, 255
        return p

    def test_S20606_the_empty_share_counts_cells(self):
        p = self.picture()
        self.assertEqual(0, ink.ink_of(p, 1).sum())
        p[20:30, 20:40, :3] = 255
        self.assertAlmostEqual(2 / 60, check.filled(ink.ink_of(p, 1), 1))
        self.assertEqual((20, 20, 60, 30), ink.bands_of(ink.ink_of(p, 1), 1))

    def test_S20606_a_transparent_cards_ink_is_what_is_drawn(self):
        p = np.zeros((60, 100, 4), dtype=np.uint8)
        p[20:30, 20:40, 3] = 255  # black letters on nothing
        self.assertEqual((20, 20, 60, 30), ink.bands_of(ink.ink_of(p, 1), 1))
        p[20:40, 90:, 3] = 255
        self.assertIn('right', check.edge_ink(ink.edge_of(p, 1, check.INK), card(), 1)[0])

    def test_S14810_a_sliver_is_a_finding_where_it_draws(self):
        p = self.picture(w=100, h=80)
        cut = {'t': 'RowBlock', 'g': 0, 'x': 0, 'y': 72, 'w': 100, 'h': 8, 'fw': 100, 'fh': 30, 'cut': True}
        self.assertIsNone(check.slivers(card(items=[cut], h=80.0), ink.ink_of(p, 1), 1))
        p[74:77, 12:28, :3] = 255
        self.assertIn('27%', check.slivers(card(items=[cut], h=80.0), ink.ink_of(p, 1), 1)['value'])

    def test_S14810_a_cut_items_first_pixels_are_a_sliver(self):
        p = self.picture(w=100, h=80)
        cut = {'t': 'RowBlock', 'g': 0, 'x': 0, 'y': 60, 'w': 100, 'h': 14, 'fw': 100, 'fh': 30, 'cut': True}
        p[72:74, 12:28, :3] = 255
        self.assertIn('sliver', check.slivers(card(items=[cut], h=80.0), ink.ink_of(p, 1), 1)['what'])
        # Faded by its list, what little shows of a third or more of it is the design's.
        self.assertIsNone(check.slivers(card(items=[dict(cut, op=0.4)], h=80.0), ink.ink_of(p, 1), 1))
        self.assertIsNotNone(check.slivers(card(items=[dict(cut, y=72, h=8, op=0.4)], h=80.0), ink.ink_of(p, 1), 1))
        p[64:74, 12:28, :3] = 255
        self.assertIsNone(check.slivers(card(items=[cut], h=80.0), ink.ink_of(p, 1), 1))

    def test_S20606_a_text_the_picture_does_not_show_is_none(self):
        p = self.picture()
        p[25:35, 30:60, :3] = 200
        c = card(text('Northern Lights', x=28, y=22, w=40, h=16), text('Aurora Quartet', x=75, y=22, w=10, h=16, kept=0))
        self.assertEqual(['Northern Lights'], [t['tx'] for t in cardfacts.drawn(c, p, 1)['ink']])

    def test_S20606_the_ground_is_the_cards_not_its_buttons(self):
        p = self.picture(w=40, h=40)
        p[6:34, 6:34, :3] = 200
        self.assertEqual((6, 6, 6, 6), ink.bands_of(ink.ink_of(p, 1), 1))

    def test_S20606_ink_on_the_edge(self):
        p = self.picture()
        c = card()
        edge = lambda c: check.edge_ink(ink.edge_of(p, 1, check.INK), c, 1)
        self.assertIsNone(edge(c))
        p[20:40, 90:, :3] = 255
        # A drawing the facts have no box for is listed, one they name is a finding, a graph is its design.
        self.assertFalse(edge(c)[1])
        found, told = edge(card({'t': 'Rectangle', 'x': 60.0, 'y': 20.0, 'w': 40.0, 'h': 20.0}))
        self.assertTrue(told)
        self.assertEqual('ink on the card\'s edge at the right', found['what'])
        self.assertIsNone(edge(dict(c, plots=[{'x': 50, 'y': 0, 'w': 50, 'h': 60}])))
        # Letters that end inside the card are near its edge, not cut; letters past it are.
        self.assertIsNone(edge(card(text('Now', x=60, y=20, w=39, h=20))))
        self.assertTrue(edge(card(text('Now', x=60, y=20, w=60, h=20)))[1])

    def test_S20606_a_texts_letters_are_the_pictures(self):
        p = self.picture()
        p[25:35, 30:60, :3] = 255
        t = text('42', x=10, y=20, w=80, h=20, ink={'x': 0, 'y': 20, 'w': 80, 'h': 20}, hid=[4, 0, 0, 0], see={'x': 0, 'y': 0, 'w': 100, 'h': 60})
        got = cardfacts.measured(card(t), ink.ink_of(p, 1), 1)['ink'][0]
        self.assertEqual((30, 25, 30, 10), tuple(got['ink'][k] for k in 'xywh'))
        self.assertEqual(0, max(got['hid']))


class Output(unittest.TestCase):
    def test_S20606_the_walk_fits_its_pages_and_skips_the_natural(self):
        sheets = [s.split(',') for s in cardfacts.pages(cardfacts.WALK, (300, 60))]
        boxes = [b for s in sheets for b in s[1:]]
        self.assertEqual(len(set(cardfacts.WALK) - {(300, 60)}), len(boxes))
        self.assertTrue(all(s[0] == 'wrap' for s in sheets))

    def test_S20606_one_row_a_fault_with_its_boxes(self):
        row = {'kind': 'cpu', 'style': 'tile', 'state': 'sample', 'theme': 'dark'}
        found = [dict(row, box=b, **check.finding('small', '"a|b" under 9', '8.6')) for b in ('40x40', '60x60')]
        lines = [l for l in check.table(found, []).splitlines() if l.startswith('| fault')]
        self.assertEqual(1, len(lines))
        self.assertIn('40x40 (8.6); 60x60 (8.6)', lines[0])
        self.assertIn('a\\|b', lines[0])


if __name__ == '__main__':
    unittest.main()
