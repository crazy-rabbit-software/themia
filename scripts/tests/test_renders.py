"""[S-14341] What the shared render pass draws (scripts/renders.py). usage: python -m unittest discover -s scripts/tests"""
import os
import sys
import tempfile
import unittest

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

import renders  # noqa: E402


class States(unittest.TestCase):
    def test_S14341_no_check_draws_a_state_that_reads_this_pc(self):
        shared = renders.Renders.__new__(renders.Renders)
        shared.catalog = lambda: [{'id': 'screenTime', 'states': ['sample', 'packaged', 'empty']}, {'id': 'divider', 'states': []}]
        self.assertEqual({'screenTime': ['sample', 'empty'], 'divider': ['']}, shared.states(['screenTime', 'divider']))


FAKE = '''"""A stand-in for Themia.exe --render widget-batch: a kind named bad fails, one named stuck times out."""
import json, sys
jobs = json.load(open(sys.argv[3], encoding='utf-8'))['jobs']
if any('--lang' in j['args'] for j in jobs):
    print('widget-batch: refused: job 0: --lang goes on the command line')
    sys.exit(64)
failed = []
for j in jobs:
    kind, png = j['args'][:2]
    print('batch: start', j['id'])
    if kind == 'stuck':
        print('batch: timeout', j['id'])
        sys.exit(3)
    open(png, 'w').write(kind)  # a failed job may leave files too
    if kind == 'bad':
        print('widget: it broke')
        failed.append(j['id'])
    print('batch: done', j['id'], 'failed' if kind == 'bad' else 'ok')
if failed:
    print(f'batch: failed {len(failed)} of {len(jobs)}: {", ".join(failed)}')
    sys.exit(6)
print('batch: finished', len(jobs))
'''


class Arguments(unittest.TestCase):
    def test_S1917_a_job_asks_for_the_state_its_kind_has_and_no_other(self):
        self.assertEqual('stale', renders.Job('email', state='stale').args('a.png')[-1])
        self.assertNotIn('--state', renders.Job('divider').args('a.png'))


class Batches(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        fake, self.exe = os.path.join(folder.name, 'fake.py'), os.path.join(folder.name, 'Themia.cmd')
        with open(fake, 'w', encoding='utf-8') as f:
            f.write(FAKE)
        with open(self.exe, 'w', encoding='utf-8') as f:
            f.write(f'@"{sys.executable}" "{fake}" %*\n@exit /b %errorlevel%\n')
        slots = os.environ.get('THEMIA_RENDER_SLOTS')
        os.environ['THEMIA_RENDER_SLOTS'] = os.path.join(folder.name, 'slots')
        self.addCleanup(lambda: os.environ.pop('THEMIA_RENDER_SLOTS') if slots is None else os.environ.update(THEMIA_RENDER_SLOTS=slots))
        self.cache = os.path.join(folder.name, 'cache')

    def draw(self, *kinds, flags=()):
        shared = renders.Renders(self.exe, cache=self.cache, workers=1, say=lambda text: None)
        jobs = [renders.Job(k, flags=flags) for k in kinds]
        drawn = shared.render(jobs)
        return shared, {j.kind: drawn[j] for j in jobs}

    def test_S14340_a_batch_with_a_failed_job_marks_that_job_alone(self):
        shared, drawn = self.draw('clock', 'bad', 'cpu')
        self.assertEqual({'clock': True, 'bad': False, 'cpu': True}, {k: r.drawn for k, r in drawn.items()})
        self.assertEqual('widget: it broke', drawn['bad'].why)
        self.assertIsNotNone(shared._cached(renders.Job('clock', flags=())))
        self.assertIsNone(shared._cached(renders.Job('bad', flags=())))  # drawn again the next time

    def test_S14340_a_timeout_costs_its_own_job(self):
        _, drawn = self.draw('clock', 'stuck', 'cpu')
        self.assertEqual({'clock': True, 'stuck': False, 'cpu': True}, {k: r.drawn for k, r in drawn.items()})
        self.assertTrue(drawn['stuck'].timed_out)

    def test_S14340_a_refused_file_says_why_for_every_job(self):
        _, drawn = self.draw('clock', 'cpu', flags=('--lang', 'de'))
        self.assertFalse(any(r.drawn for r in drawn.values()))
        self.assertTrue(all('--lang goes on the command line' in r.why for r in drawn.values()))


if __name__ == '__main__':
    unittest.main()
