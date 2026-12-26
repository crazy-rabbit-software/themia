# Ping

The module `ping` ([S-6911]): one host's latency, its last hour and its facts: is the connection up, and is it quick. Its
statistics one by one are `pingFacts`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what
the meters share (the card that decides what stands where at every size [S-20950]..[S-20966], its line for no answer [S-21387],
the meter framework [S-1120]..[S-1126], [S-1762], [S-1167], the system hub [S-2500]..[S-2513] with its one
prober per host [S-2508], the row of a fact [S-21003]); the probe's rules are the SDK's with their root tags ([S-109] the host
checked at both boundaries, `HostAddress` and the shared host line, `PingHostLine`; [S-1170] the status, `PingStats`).

Owning files: everything in this folder: `PingModule.cs` (descriptor, view factory, menu lines,
JSON context), `PingConfig.cs` (its host and what it asks the hub, `IReadsSystem`), `PingMeter.cs` (the
reading as the card's facts, `PingMeter.Say`, pure; the Refresh command), `PingHour.cs` (what its held probes say, pure), `PingWords.cs` (what the
card writes of it, pure), `PingMenu.cs` (its properties menu: the host, the time span), `Localization/Locales/` (its
own `PingStr`, its new words English until translated). There is no view of its own: `MeterCard` over `PingMeter`. Tests: `Tests/`; its config under the root's rules is the module
host's `PingHostTests`.

- One design, no styles: root [S-21400].
- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-21380]** **The word** (`PingPaces.Of`): over the average of the last minute's answers, as it is written in whole
  milliseconds: to 30 Quick, to 80 Fine, to 150 Slow, above it Very slow; none without an answer in that minute. Tests
  `PingHourTests.S21380_`.
- **[S-21381]** **What the probes say** (`PingHour.Read`, over the points held, [S-21389]): whether the newest was answered ([S-1170]), the span's figures
  (`PingWindow`), and how long the host has been silent, counted
  back over the unanswered probes past the span too. A point with no probe (the PC slept) is no loss and ends a silence. Tests
  `PingHourTests.S21381_`.
- **[S-21382]** **The line under the latency** (`PingWords.Context`), wordings from long to short: "Quick, none lost", "Quick" (of what
  span the legend says); with losses the loss first, "3 lost, pace quick" (the word names what it judges, so the loss is never called fine), in a line or a row "3 lost" alone; silent "No answer for 3m" (`PingWords.Silent`, the
  length by `Formatting.Duration`), under a minute "No answer"; before the first probe is back "Reading…". Tests `PingWordsTests.S21382_`.
- **[S-21383]** **The slowest answer** (`PingWords.Slowest`, its span and its time the meters' own words, [S-20956]): "Slowest 38 ms in the last hour" beside that line,
  "Slowest 38 ms at 10:33" over the graph. A figure without its unit is in milliseconds; seconds keep theirs in the least card ("1.2s"). A latency is held at "888 ms", a count of losses at three digits, a silence at two of hours
  and minutes and a word at the longest of the four, so a card's form never follows what the host answers. Tests `PingWordsTests.S21383_`.
- **[S-21384]** **Its facts** (`PingWords.Rows`), rows in the order a larger card adds them: Average, Fastest,
  Varies by (the jitter), Answered "717 of 720"; one with no figure has no row. Tests `PingWordsTests.S21384_`.
- **[S-21386]** **What the card says** (`PingMeter.Say`): the latency, the word, the slowest answer, a graph scaled to it, as a latency has no
  whole to be a part of (never under 1 ms), in
  which a lost probe is a gap. **No answer is a state of its own**: "Offline" in Critical, "--" where the word has no room, with "No answer for 3m" or "Offline" beside it, for how
  long, the unanswered stretch along the graph's foot ([S-21387]), the rows still there. Tests `PingWordsTests.S21386_`.
- **[S-1174]** Ping "Refresh" on the card's menu probes now; a probe already out is the answer
  coming, so it is not doubled ([S-106]).
- **[S-1175]** Its options are on the properties menu ([S-3719], user request 2026-10-19), no settings
  page: Host (the host measured at its end, the default resolver while none is typed;
  a click asks for another beside the menu, refused as typed when it is not a host, [S-109]).
- **[S-18906]** **Its title** names the host it asks, "Ping (1.1.1.1)" (WR-77), and nothing else on the card does.
- **[S-2020]** A click on the card ([S-2000]) opens Windows' network status page
  (`ms-settings:network-status`); the module decides it (`PingModule.Opens`, through `PingMeter.Opens`).

Needs a manual pass: the meter on a live desktop (a host answering, one that does not, the network
going away, Refresh).

## Ping facts (PING-FACTS)

The family project `Themia.Widget.Ping` ([S-6901], `[assembly: ThemiaWidgetFamily]`): a host's latency statistics, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the hub's one prober per host ([S-2508]), the host checked at both boundaries (`HostAddress`, the shared host line `PingHostLine`, [S-109]) and the status (`PingStats`, [S-1170]).

Owning files: everything in this folder: `PingKinds.cs`, `PingMetric.cs` (module and config bases, the part over the
host's prober, the JSON context), `PingWindow.cs` (the window's statistics), `PingCards.cs` (what each kind says on the card),
`Localization/Locales/` (its own `PingStr`). Tests: `Tests/PingMetricTests.cs`, `Tests/PingCardsTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself.
- **[S-14650]** **A widget a statistic** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `pingAverage` "Average ping", `pingMinimum` "Fastest ping", `pingMaximum` "Slowest ping", `pingJitter` "Ping jitter", `pingLoss` "Packet loss", `pingAnswered` "Pings answered", the family **Ping facts** under System
  (`AddFolderId.PingFacts`). Each is its statistic over the window ([S-2428]); each probe back is a new reading. Its options: Host, Statistics cover (the window). Refresh probes now.
- **[S-2426]** Ping statistics: the hub's prober for the host ([S-2508]), its window the prober's history, one at a time, a late
  answer dropped, a host change clears the window ([S-106], [S-107]); the host line as the meter's.
- **[S-2427]** `Window`: the latest 5–500 probes (offered 10, 30, 60, 120, 300; default 60, held for one not offered).
- **[S-2428]** Over the window: min, average and max of the answers; jitter the mean absolute difference of consecutive answers
  (a loss between two does not break the pair; under two answers, none); loss the unanswered share of every probe.
- **[S-2429]** *(Replaced by [S-22340]: no sheet; the host is named in the context.)*
- **[S-22340]** **What the cards say** (`PingCards`, pure, over the newest probes): the statistic; the ping meter's word for an average
  ("Quick") or a jitter ("Steady"), for a fastest and a slowest the average; the span; the host. "Reading…" before a probe is
  back. A gap in the series (the PC slept) is no probe and no loss. A jitter has one decimal under 10 ms, and its word follows the
  number written. A small card has a shorter name where the first leaves the figure no room ("Min", "Max", "OK").
- **[S-22341]** **A host that does not answer**: no answer in the window is no reading, "1.1.1.1 does not answer"; two probes lost in a
  row at the end replace the word by "no answer now" (one alone is chance). A jitter over one answer reads while the window fills, then
  says "only one answer".
- **[S-22342]** **The span** is what the probes held cover, in whole minutes, the rest cut ("last 5m"), under one in seconds
  ("last 50s"): never more than there is.
- **[S-22343]** **The graph** is the window's probes on their own peak (1 ms at least); a lost probe is a gap. Test `PingCardsTests.S22343_`.
- **[S-24121]** **Its bars and its line are the probes themselves**, one each, as the ping meter's ([S-22604]), and move on with every probe
  ([S-24120]). Its field stood empty on every card: its span handed over no readings. Test `PingCardsTests.S24121_`.
- **[S-22344]** **Packet loss and pings answered**: nothing lost says so ("60 of 60 answered", "none lost"). A loss has
  its level ("3 lost", caution, critical from 5 %). Neither has a graph. Tests `PingCardsTests.S22344_`.
- **[S-22347]** Every card holds the one card's rules in every box, state and language; every number is the app's formatters', and a
  card is laid by the widest answer it may say (888 ms), so its parts stay while the value moves.
- **[S-2021]** A click on the card ([S-2000]) opens Windows' network status page (`ms-settings:network-status`); every kind declares it (`PingKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

Needs a manual pass: the cards on a live desktop (a host answering, a lossy one, the network going away, a window of 300 filling).
