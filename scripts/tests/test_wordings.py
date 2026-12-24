"""[S-20606] When a larger card still says what a smaller one says (scripts/wordings.py).
usage: python -m unittest discover -s scripts/tests"""
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

import wordings  # noqa: E402


class Wordings(unittest.TestCase):
    def holds(self, small, *large):
        self.assertEqual([], wordings.Said(large).missing(small), f'{small} in {large}')

    def lacks(self, small, *large):
        self.assertNotEqual([], wordings.Said(large).missing(small), f'{small} in {large}')

    def test_S20606_a_rung_is_the_same_thing_shorter(self):
        self.holds('Traded 12 min ago', 'Last trade 12 minutes ago')
        self.holds('Full on Thu', 'Full moon on Thursday')
        self.holds('Peak 31% in the last hour', 'Last hour', 'Peak 31 %')
        self.holds('No answer', 'Offline', 'From 4:59 AM')

    def test_S20606_another_fact_or_a_shorter_wording_is_a_loss(self):
        self.lacks('in 18m', '11:00 AM', 'Design review')
        self.lacks('Moderate on Saturday', 'Moderate on Sat')
        self.lacks('4 left today', '4 left')
        self.lacks('Dark all day', 'Dark')
        self.lacks('No answer', 'Loss 2 %')

    def test_S20606_a_lower_rung_keeps_its_figures_and_a_word(self):
        shorter = lambda small, *large: wordings.Said(large).shorter(small)
        self.assertTrue(shorter('4 left today', '4 left'))
        self.assertTrue(shorter('Moderate on Saturday', 'Fair', 'Moderate on Sat'))
        self.assertTrue(shorter('78% charge', '78%, until 2:23 PM'))
        self.assertFalse(shorter('4 left today', '4'))
        self.assertFalse(shorter('in 18m', '11:00 AM'))
        self.assertFalse(shorter('Overcast', '9 °C', 'Rain 11 AM'))
        self.assertFalse(shorter('Feels 8°', 'Feels cold'))

    def test_S20606_a_day_and_a_degree(self):
        self.holds('Th', 'Thursday')
        self.holds('9 °C', '9°, overcast')

    def test_S20606_a_figure_is_rounded_where_the_box_is_small(self):
        self.holds('1.6', '\u22121.57%')
        self.holds('405.4', '405.37')
        self.holds('419', '418.62')
        self.holds('5h', 'Sunset in 5h 56m')
        self.holds('6h', '5h 56m')
        self.holds('1.2K', '1,201 steps')
        self.holds('4 PM', 'Set 4:38 PM')
        self.lacks('1.57', '1.6')
        self.lacks('31%', '32%')
        self.lacks('5h', '7h 56m')

    def test_S20606_a_scales_marks_are_no_facts(self):
        at = lambda words, x, y=100.0: {'tx': words, 'x': x, 'y': y}
        hours = [at('8 AM', 0), at('12 PM', 50), at('4 PM', 100)]
        self.assertEqual(hours, wordings.ticks(hours + [at('4 PM', 0, 10.0), at('Lunch', 0, 20.0)]))
        self.assertEqual(3, len(wordings.ticks([at('Fr', 0), at('Sat', 50), at('Sunday', 100)])))
        self.assertEqual([], wordings.ticks([at('Fri', 0), at('4 PM', 50)]))


if __name__ == '__main__':
    unittest.main()
