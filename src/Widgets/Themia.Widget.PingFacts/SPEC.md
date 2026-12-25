# Ping facts (PING-FACTS)

The family project `Themia.Widget.PingFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): a host's latency statistics, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the hub's one prober per host ([S-2508]), the host checked at both boundaries (`HostAddress`, the shared host line `PingHostLine`, [S-109]) and the status (`PingStats`, [S-1170]).

Owning files: everything in this folder: `PingKinds.cs`, `PingMetric.cs` (module and config bases, the part over the
host's prober, the JSON context), `PingWindow.cs` (the window's statistics), `PingCards.cs` (what each kind says on the card),
`Localization/Locales/` (its own `PingFactsStr`). Tests: `Tests/PingMetricTests.cs`, `Tests/PingCardsTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself. The rows, causes
  and pictures named below are not drawn.
- **[S-11023]** *(Retired by [S-14650]: no card of picked statistics.)*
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
  ("last 50s"): never more than there is. On a small card a fastest and a slowest say it before the average.
- **[S-22343]** **The graph** is the window's probes on their own peak (1 ms at least), the statistic dashed and named in the label
  ("Last 5m, average dashed"; none for a jitter), the slowest probe named at the right; on the slowest's own card that says when it
  was. A lost probe is a gap. On a wide card it is the last hour, and
  its label says the time the statistic covers ("Last hour, 5m average dashed", "Last hour of pings, jitter over 5m"). Under a jitter the
  label names the pings ("Last 5m of pings"): the line is not the jitter.
- **[S-22344]** **Packet loss and pings answered**: nothing lost draws nothing and says so ("60 of 60 answered", "none lost", a
  narrow card the time and the host). A loss has
  its level ("3 lost", caution, critical from 5 %) and a tick a probe, on a wide card the hour's, a tick a minute, lost where any of its
  probes was.
- **[S-22345]** **The rows** are the other statistics of the same window: latest or average, fastest to slowest (on a
  fastest or a slowest the other end, first), jitter; a loss, where there is one, before the range and the jitter.
- **[S-22346]** The least card writes whole milliseconds without the unit, and from a second on whole seconds with it ("2 s"); a jitter under 10 ms keeps its decimal.
- **[S-22347]** Every card holds the one card's rules in every box, state and language; every number is the app's formatters', and a
  card is laid by the widest answer it may say (888 ms), so its parts stay while the value moves.
- **[S-2021]** A click on the card ([S-2000]) opens Windows' network status page (`ms-settings:network-status`); every kind declares it (`PingKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

Needs a manual pass: the cards on a live desktop (a host answering, a lossy one, the network going away, a window of 300 filling).
