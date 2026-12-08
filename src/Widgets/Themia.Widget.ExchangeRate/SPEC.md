# Exchange rate (ONLINE-2)

The module `exchangeRate` ([S-6911]): the ECB's reference rate of one pair as a **reading**. An atom
([S-11170]..[S-11172]): its 90 days are the `exchangeHistory` atom, the old Exchange rates card (id
`exchangeRates`, gone) the ready-made group "Exchange rates": its Number style is this atom, its Chart
style the group. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections and what the online widgets share (Air quality,
rain and exchange rates: the ECB document's wire [S-5141], the published codes [S-5142] and the cross
rates [S-5145] in the SDK's `ExchangeRates.cs`, the stale rule [S-5160], the offline shelf
[S-5161]; the Readout's fold of a change [S-6707] and the state row [S-6734]; the background web sync
[S-2663]).

Owning files: everything in this folder: `ExchangeRateModule.cs` (descriptor, view factory, menu
lines, JSON context, its glyph), `ExchangeRateConfig.cs` (over the SDK's `ExchangePairConfig`, which the history shares), `ExchangeRateView.cs` (it
reads the table through `IWidgetHost.Rates`), `RatesLayout.cs` (its item, its shape and its size), `RatesText.cs`; its menu lines are the SDK's `ExchangePairLines`
(base, currency and the source line, with their words in the SDK's `rates` area); `Preview/` (Debug
renders: `--state sample|stale`, the SDK's `SampleRates`), `Localization/Locales/` (its own `ExchangeRateStr`). Tests: `Tests/ExchangeRateTests.cs` (run by `tests/Themia.Modules.Tests`); the document's
and the cross rates' own tests stay Core's (`OnlineWidgetsTests`, `S5141_`, `S5143_`, `S5145_`).

- **[S-5140]** The ECB's euro reference rate of **one pair** (user decision; several pairs are several
  widgets): what one unit of the base buys of the quote. Works out of the box (no setup).
- **[S-5143]** The base is empty by default, meaning the Windows region's currency
  (`GetUserDefaultGeoName` → `RegionCurrency`, read with the regional format on every state change):
  CHF for Switzerland and Liechtenstein, USD for the US, the euro for the euro area and anywhere
  unmapped. The quote is empty by default, meaning the euro, or the dollar for a euro base
  (`ExchangeRules.DefaultQuote`); a quote that is the base itself is that default too
  (`EffectiveQuote`).
- **[S-5144]** Repair at load: a base or quote that is not a published code follows its default,
  said; a published one is upper-cased.
- **[S-5146]** The reading is one item of the item base ([S-16957], `ItemFace`, `RatesLayout.Item`; owner, 2026-12-08, of
  the single readings: "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed sizes, no
  giant icons"): the exchange glyph, the pair as its name ("EUR per CHF"), the day change as its line ("+0.21%"; a rise and
  an unchanged rate secondary, a fall Critical, no green, [S-6706]; no earlier day: the rate's day, "ECB, 5 December") and
  the rate as the reading at its end. No bar: a rate is no share. No table yet, or the latest day lacking either code: the
  face stays, "--" at its end and the fetch's sentence (or "Not published") its line ([S-12813]). The rate's day is on its
  hover ("Rate published by the ECB on …", [S-12481]: no card has a header to say it), and the status's problem glyph
  stands over the top end while the table on screen is one the last refresh could not improve on ([S-7042]); the item's
  parts end before it. No alignment: the item's parts stand where the item base puts them. It needs no setup ([S-5140]).
- **[S-11150]** **An atom**: the reading alone, the same at every size in its range; no styles (the old
  Number style is this atom, the Chart style the ready-made group "Exchange rates", [S-11172]).
- **[S-11151]** **Sizes** (`RatesLayout.Sizing`, the item base's one face `ItemLayout.Face`): one item tall at every
  width, from the least that holds the glyph, the start of its line and the widest rate to a relaxed most; extra width is
  room between the texts and the rate. It no longer scales as one.
- **[S-5147]** One `RatesInterest` for all exchange-rate widgets; asked every three hours, no setting
  (`OnlineCadence.Rates`): the ECB publishes once per working day around 16:00 CET.
- **[S-5148]** Its options are all on the properties menu ([S-3719], user request 2026-10-19; the SDK's
  `ExchangePairLines`, the history's too); it has no settings page. Appearance ([S-3723]), then **Base currency** (Windows region first, naming
  it) and **Currency** (the default first, naming it), each a search ([S-3722]) over the published
  codes that start with what is typed, the one that holds with the dot; then the source's credit as
  a note. (Tests `ExchangeRateMenuTests`.)
- **[S-6167]**, **[S-6168]** *(Retired by [S-11150]: no styles; the 90 days are the `exchangeHistory` atom, [S-11155].)*

Needs a live pass: the widget against the real service (an ECB publication day and a weekend),
offline with a restored shelf, and the Windows region read (`GetUserDefaultGeoName`) in the packaged build.
