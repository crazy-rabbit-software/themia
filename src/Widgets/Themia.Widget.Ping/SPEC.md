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
