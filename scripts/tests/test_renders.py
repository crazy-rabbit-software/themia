"""[S-14341] What the shared render pass draws (scripts/renders.py). usage: python -m unittest discover -s scripts/tests"""
import os
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

import renders  # noqa: E402


class States(unittest.TestCase):
    def test_S14341_no_check_draws_a_state_that_reads_this_pc(self):
        shared = renders.Renders.__new__(renders.Renders)
        shared.catalog = lambda: [{'id': 'screenTime', 'states': ['sample', 'packaged', 'empty']}, {'id': 'divider', 'states': []}]
        self.assertEqual({'screenTime': ['sample', 'empty'], 'divider': ['']}, shared.states(['screenTime', 'divider']))


if __name__ == '__main__':
    unittest.main()
