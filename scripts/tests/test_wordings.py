"""[S-20606] When a larger card still says what a smaller one says (scripts/wordings.py).
usage: python -m unittest discover -s scripts/tests"""
import json
import os
import re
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

    def test_S20606_the_day_the_air_changes_is_one_fact(self):
        self.holds('Until Saturday', 'Moderate on Saturday')
        self.holds('Moderate on Sat', 'Air quality', 'Until Saturday')
        self.holds('Moderate until Saturday', 'Until', 'Saturday')
        self.holds('Good tomorrow', 'Until tomorrow')
        self.lacks('Until Saturday', 'Moderate on Sat')
        self.assertTrue(wordings.Said(['Moderate on Sat']).shorter('Until Saturday'))
        self.assertFalse(wordings.Said(['Moderate on Sun']).shorter('Until Saturday'))
        self.lacks('Moderate on Saturday', 'Until Sunday')
        self.lacks('Rain on Saturday', 'Until Saturday')
        self.lacks('Until Saturday', 'Rain on Sunday')

    def test_S20606_a_devices_type_is_which_device(self):
        self.holds('MX Master 3S', 'Mouse', '64%')
        self.holds('Mouse', 'MX Master 3S 64%')
        self.holds('Surface Headphones 2', 'Audio')
        self.lacks('MX Master 3S', 'Keyboard')
        self.lacks('Mouse 64%', 'MX Master 3S')

    def test_S20606_the_samples_devices_are_all_known(self):
        root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
        known = {name for device in wordings.DEVICES for name in device}
        for path in ('src/Themia.App/Shell/Gallery/SampleLists.cs', 'src/Widgets/Themia.Widget.Bluetooth/Samples/BluetoothView.Sample.cs',
                     'src/Widgets/Themia.Widget.DeviceBatteries/Samples/DeviceBatteriesView.Sample.cs'):
            with open(os.path.join(root, path), encoding='utf-8') as f:
                source = f.read()
            # A saved Wi-Fi network (Connected: next) is no device.
            named = {b or a for a, b in re.findall(r'new(?: BluetoothDeviceEntry)?\("([^"]+)", (?!Connected:)(?:"([^"]+)", DeviceKind)?', source)}
            named = {n for n in named if not re.match(r'\w+[:#]', n)}
            self.assertTrue(named, path)
            self.assertEqual(set(), {n.casefold() for n in named} - known, path)
        for kind, stem in (('Bluetooth', 'widgetsA.bluetooth.kind.'), ('DeviceBatteries', 'deviceBatteries.kind.')):
            with open(os.path.join(root, f'src/Widgets/Themia.Widget.{kind}/Localization/Locales/en.json'), encoding='utf-8') as f:
                words = {v.casefold() for k, v in json.load(f).items() if k.startswith(stem) and isinstance(v, str)}
            self.assertEqual(set(), words - known - {'device'})

    def test_S20606_the_span_in_its_short_words_is_a_lower_rung(self):
        ladder = ['11.3 GB read in the last hour', '11.3 GB read in 1h', '11.3 GB in 1h']
        for n, small in enumerate(ladder):
            for large in ladder[:n]:
                self.holds(small, large)
            for large in ladder[n + 1:]:
                self.lacks(small, large)
                self.assertTrue(wordings.Said([large]).shorter(small), f'{small} in {large}')
        self.holds('Peak 74% in 12m', 'Peak 74%', 'Last 12m')
        self.holds('in 1h', 'Last hour')
        self.assertTrue(wordings.Said(['11.3 GB in 1h']).shorter('in the last hour'))
        self.assertFalse(wordings.Said(['11.3 GB in 5m']).shorter('in the last hour'))
        self.lacks('in 1h', '11:00 AM')

    def test_S20606_a_share_and_its_amounts(self):
        self.holds('Memory 28%', '2.3 of 8 GB memory')
        self.holds('50%', '512 MB of 1 GB')
        self.lacks('Memory 31%', '2.3 of 8 GB memory')
        self.lacks('28%', '2.3 GB')
        self.lacks('2.3 of 8 GB', '28%')
        self.assertTrue(wordings.Said(['Memory 28%']).shorter('2.3 of 8 GB memory'))
        self.assertFalse(wordings.Said(['Memory 61%']).shorter('2.3 of 8 GB memory'))

    def test_S20606_a_unit_a_title_names(self):
        self.holds('5 min', 'Minutes', '5')
        self.holds('5h', 'Hours of sleep', '5')
        self.holds('31 kWh', 'kWh', '31')
        self.lacks('31 kWh', 'Power', '31')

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
