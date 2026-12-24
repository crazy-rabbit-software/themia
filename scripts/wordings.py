"""[S-20606] Whether a card still says what a smaller one says, for the size check (scripts/size-check.py). The rule is the design's:
a larger box never says less. What this module decides is when two wordings are one fact:

- a line has a ladder of wordings, each the same thing said shorter ("in the last hour" / "Last hour", "Traded" / "Last trade",
  "on Thu" / "on Thursday"), so a larger card may say it in other words of the same stem, in another order, without the little
  words, and longer. Said in fewer words there ("Sat" for "Saturday", "4 left" for "4 left today") it is a lower rung of the same
  line: no fact lost, but a wording the larger card had room for (`Said.shorter`: a warning);
- a figure is rounded where the box is small ("-1.6%" / "-1.57%", "5h" / "5h 56m", "419" / "418.62"): the same figure, less
  exact. The other way round it is a loss;
- two wordings that share no word are one fact only where the app says so in one place: LADDERS, each with its source.

Another figure, another word or a word gone is another fact, and a loss. What a text means the render's facts do not say, so a line
that is reworded from the ground up in a larger card reads as a loss until its ladder stands here.
"""
import re

HELD = 32  # letters: a name this long stands whole wherever a smaller box shows it whole; a longer one may end in an ellipsis
# Words that carry no fact of their own.
LITTLE = frozenset('a an and at by for from in is it now of on or than the then to until with'.split())
# The rungs of one line that share no word, each set as the app writes it.
LADDERS = (
    {'offline', 'no answer'},  # ping: a host that is silent (Locales/ping: ping.offline, ping.noAnswer)
    {'no wireless', 'every radio is off'},  # airplane mode (Locales/toggles: toggles.fact.noWireless, .noRadio)
)
DAYS = {'mo', 'tu', 'we', 'th', 'fr', 'sa', 'su'}
ENDINGS = ('ing', 'ed', 'es', 'er', 'ly', 'd', 'e', 'r', 's', 'y')
TOKEN = re.compile(r'(?P<clock>\d{1,2}:\d{2})|(?P<number>\d+(?:[.,]\d+)*)|(?P<word>[^\W\d_]+)')
THOUSANDS = {'k': 1e3, 'm': 1e6}


def tokens(text):
    """A text as its clock times ('clock', minutes), figures ('number', value, decimals) and words ('word', the word, whether
    it is a unit set against its figure)."""
    out, end = [], None
    # A degree's scale is the setting's, not the reading's.
    for m in TOKEN.finditer(re.sub(r'°\s?[cf]\b', '°', text.casefold())):
        if m['clock']:
            hours, minutes = m['clock'].split(':')
            out.append(('clock', int(hours) * 60 + int(minutes)))
        elif m['number']:
            out.append(('number', *value_of(m['number'])))
        else:
            out.append(('word', m['word'], m.start() == end))
        end = m.end() if m['number'] else None
    return out


def value_of(digits):
    """A written figure's value and decimals: "1,201" is a thousand, "1.57" and "1,57" are not."""
    whole = re.fullmatch(r'\d{1,3}(?:,\d{3})+(?:\.(\d+))?', digits)
    if whole:
        return float(digits.replace(',', '')), len(whole[1] or '')
    head, _, tail = digits.replace(',', '.').partition('.')
    tail = tail.replace('.', '')
    return float(f'{head}.{tail or 0}'), len(tail)


def stem(word):
    """A word without its ending, never under four letters: "traded" and "trade" are "trad"."""
    for ending in ENDINGS:
        if word.endswith(ending) and len(word) - len(ending) >= 4:
            return word[:-len(ending)]
    return word


class Said:
    """What a card says, ready to be asked for the texts of a smaller one."""

    def __init__(self, texts):
        self.texts = list(texts)
        self.lines = [' '.join(re.findall(r'\w+', t.casefold())) for t in texts]
        found = [t for text in texts for t in tokens(text)]
        self.words = {t[1] for t in found if t[0] == 'word'}
        self.stems = {stem(w) for w in self.words}
        self.numbers = {t[1:] for t in found if t[0] == 'number'}
        self.clocks = {t[1] for t in found if t[0] == 'clock'}
        # "5h 56m" is 5.93 hours, which a small box rounds.
        self.lengths = {'h': [int(h) + int(m) / 60 for text in texts for h, m in re.findall(r'(\d+)\s?h\w*\s(\d+)\s?m', text.casefold())],
                        'd': [int(d) + int(h) / 24 for text in texts for d, h in re.findall(r'(\d+)\s?d\w*\s(\d+)\s?h', text.casefold())]}

    def missing(self, text):
        """The words and figures of a text of a smaller card that this one does not say, as written there."""
        line = ' '.join(re.findall(r'\w+', text.casefold()))
        for ladder in LADDERS:
            if line in ladder and any(f' {rung} ' in f' {at} ' for rung in ladder for at in self.lines):
                return []
        all_of = tokens(text)
        out = []
        for n, token in enumerate(all_of):
            if token[0] == 'word':
                if token[1] not in LITTLE and not self.word(token[1], token[2]):
                    out.append(token[1])
            elif token[0] == 'clock':
                if not self.clock(token[1]):
                    out.append(f'{token[1] // 60}:{token[1] % 60:02}')
            elif not self.number(*token[1:], unit=next((t[1] for t in all_of[n + 1:n + 2] if t[0] == 'word' and t[2]), '')):
                out.append(f'{token[1]:.{token[2]}f}')
        return out

    def shorter(self, text):
        """Whether one line here says the text with words left out or cut short and all its figures: a lower rung of the same line
        ("4 left" for "4 left today", "Moderate on Sat"). A figure left without any word of its own ("4") is no rung of it."""
        gone = set(self.missing(text))
        if any(any(c.isdigit() for c in word) for word in gone):
            return False
        asked = [t for t in tokens(text) if t[0] != 'word' or t[1] not in LITTLE]
        for line in self.texts:
            here = Said([line])
            left = here.missing(text)
            kept = [t for t in asked if t[0] != 'word' or t[1] not in left]
            words = [t for t in tokens(line) if t[0] == 'word' and not t[2]]
            if kept and words and not any(any(c.isdigit() for c in word) for word in left):
                return True
        return False

    def word(self, word, unit):
        if word in self.words or len(word) >= 4 and stem(word) in self.stems:
            return True
        if unit and word == 'k':
            return True  # its figure is asked in thousands
        if word in DAYS and any(w.startswith(word) for w in self.words):
            return True
        # Shorter there, longer here: "Thu" and "Thursday", a unit's letter and its word.
        return (unit or len(word) >= 3) and any(w.startswith(word) for w in self.words)

    def clock(self, minutes):
        # A clock may stand its hour and minutes in two texts.
        return minutes in self.clocks or {(float(minutes // 60), 0), (float(minutes % 60), 0)} <= self.numbers

    def number(self, value, decimals, unit=''):
        if any(rounds(exact, value, decimals) for exact, more in self.numbers if more >= decimals):
            return True
        if any(rounds(length, value, decimals) for length in self.lengths.get(unit[:1], [])):
            return True
        if unit in THOUSANDS and any(rounds(exact / THOUSANDS[unit], value, decimals) for exact, _ in self.numbers if exact >= 1000):
            return True
        return decimals == 0 and any(value in (at // 60, at % 60) for at in self.clocks)


def rounds(exact, value, decimals):
    """Whether a figure is another, rounded or cut to its decimals."""
    step = 10 ** -decimals
    return -1e-9 <= exact - value < step - 1e-9 or abs(exact - value) <= step / 2 + 1e-9


def ticks(texts):
    """The texts that are a scale's marks: three or more hours, bare figures or weekdays in one row or column ("8 AM  12 PM  4 PM",
    "Fr  Sa  Su"). A scale has as many as its room, as short as its room, and none is a fact of its own."""
    marks = [t for t in texts if re.fullmatch(r'\d{1,2}(:\d{2})?(\s?[ap]\.?m\.?)?|midnight|noon|(mo|tu|we|th|fr|sa|su)([a-z]?|[a-z]*day)|[mtwfs]|today|now', t['tx'].strip().casefold())]
    return [t for t in marks if sum(abs(o['y'] - t['y']) <= 1 for o in marks) >= 3 or sum(abs(o['x'] - t['x']) <= 1 for o in marks) >= 3]
