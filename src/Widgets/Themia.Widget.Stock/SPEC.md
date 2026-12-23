# Stocks (OFF-E, ONLINE-2)

The module `stock` ([S-6911]): a stock's or a coin's **price**, or a currency pair's **exchange rate**, as the item base's
item, offered as two widgets, **Stock** and **Exchange rate** (its presets, [S-17705]). Until 2026-12-08 these were four
kinds: `stock`, `exchangeRate` and their charts `stockHistory` ("Stock chart") and `exchangeHistory` ("Rate history"); the
owner, that day: "the stock and exchange rate widget should be unified into one, and the stock chart and rate history should
be removed (as they are integrated into the stocks widget now)". Its tags are this file's alone; the root `SPEC.md` holds
the host's sections and what the host and the widget share (Feed, stocks and the web widgets: the stored quotes [S-1300],
the exchange's clock [S-1309], one baseline for the colour, the change and the line [S-2775], in the SDK's `MarketQuote`,
`TickerQuote` and `ExchangeTime`; Air quality, rain and exchange rates: the ECB document's wire [S-5141], the published
codes [S-5142] and the cross rates [S-5145] in the SDK's `ExchangeRates.cs`, the stale rule [S-5160], the offline shelf
[S-5161]; the online widgets' state row [S-6734]; the background web sync [S-2663]; the market cadence [S-3780]).

Owning files: everything in this folder: `StockModule.cs` (descriptor, its two presets, view factory, menu lines, JSON
context), `StockConfig.cs` (what it shows, its style, over the SDK's `StockQuoteConfig`: the instrument and its period;
the pair an `IExchangePair`), `StockView.cs` (the quote through `IWidgetHost.Quotes`, the rates table through
`IWidgetHost.Rates`, the SDK's `SkyFeed`; the item base's `ItemList` or `ItemGraphFace`), `StockView.Links.cs` (its
moments), `StockView.Logo.cs` (the company's logo as the lead, [S-17708]), `StockLayout.cs` (its one item, its shape, its graph and its size), `StockHolding.cs` (shares owned),
`StockMenu.cs` (its lines: what it shows, then the SDK's `StockQuoteLines` for the symbol and the period or the SDK's
`ExchangePairLines` for the pair; the holding and the closed market its own), `Preview/` (`--state
sample|falling|stale|held|extended`: the SDK's `SampleQuote` and `SampleRates`), `Localization/Locales/` (its own `StockStr`; the
symbol's, the period's, the pair's and the states' words in the SDK's `stocks` and `rates` areas). Tests: `Tests/` (run by
`tests/Themia.Modules.Tests`; `ReadingGraphStylesTests` there holds it beside the readings); the quote rules' and the
document's own tests stay Core's (`StockWidgetTests`, `MarketQuoteTests`, `OnlineWidgetsTests`).

## What it shows

- **[S-17700]** **One widget, a stock or an exchange rate** (`StockConfig.Shows`: `stock`, the default, or `exchangeRate`).
  Its page starts with **Shows** (Stock, Exchange rate); under it only that subject's own lines (a stock's [S-2778], a
  rate's [S-5148]); the other subject's settings stay in the config for when it is shown again. Only the subject asks
  anything of the sync: a stock its quote (`QuoteInterest`, none without a symbol), a rate the one rates table
  (`RatesInterest`, [S-5147]); a stock waits for its symbol (Set up: "Choose a symbol"), a rate needs no setup ([S-5140]).
  A group's page sets a stock's symbol and period (`stockSymbol`, `stockTimeframe`) and a rate's pair (`exchangePair`), each
  only on the widgets showing that subject (`IOffersShared`). A click opens a stock's page ([S-2039]); a rate opens nothing.
  An unknown subject is repaired to a stock, logged. (Tests `StockTests.S17700_`, `StockRateMenuTests.S17700_`.)
- **[S-17701]** **The item** (owner, 2026-12-08: "in the end the stock widget is just a base design with a different
  datasource"): the readings' item ([S-17190], `ItemShape.Device` without a bar; `StockLayout`), Memory's to the DIP: the
  lead glyph at 28 in its 36 (the market's for a stock, the currency exchange's for a rate), the title (a stock's symbol or
  a coin's name, [S-1311]; a rate's pair, "EUR per CHF", [S-5146]), the detail line (the day's change, secondary while it
  rises or holds, Critical while it falls, no green, [S-6706]) and at the end the value block (WR-21, [S-17600]): the number
  right-aligned at the item's one value edge, its unit small under it: a stock's quote currency ("USD"), a rate's quote
  currency ("EUR": the currency the rate is in, so both subjects have the same block). No bar: a price is no share. One
  item tall (60), its least the glyph, the change's start and the widest block ("88,888.88" over "USD"), a new one 300 wide
  as every single reading's ([S-17190], WR-19); extra width is room between the texts and the number. (Tests
  `S17701_`, `ReadingGraphStylesTests.S17702_`.)
- **[S-17702]** **Styles**, the readings' three ([S-17603]; owner, 2026-12-08: "same graph design should be done for the
  stocks and exchange rates widget"): **Value** (stored `number`: the item alone), **Graph behind** (the history faint behind
  the item, the card one item tall) and **Graph below** (the history under the item, a plot of 30 to 180, a new one 60:
  120 tall), the shared labels (`styles.reading.*`), the item base's graph part (`ItemGraphFace`, `ItemGraphs.Sizing`).
  [S-18686] Its one Style picker holds the item alone in each item base and the two graphs, five choices (WR-60, the
  session lead's call, so the page never holds two lines called Style): **Row** (`row`, the default), **Thin row**
  (`thinRow`), **Tile** (`tile`), **Graph behind** (`graphBehind`), **Graph below** (`graphBelow`), named by the bases' own
  words (`items.base.*`) and the readings'. Stored as before, `style` (number, graphBehind, graphBelow) and `itemBase`: a
  base choice sets the Value style in that base, a graph choice leaves the stored base (a graph keeps the row item); the
  choices are `StockConfig`'s `IStyled` view of that pair, and the stock has no item base line of its own
  (`IItemBase.OffersBase` false). Tests `StockTests.S17702_its_one_style_picker…`, `StockRateMenuTests`. In each style:
  the item stays the same item, the same size, in the same place in every style and at every size (WR-18); only the plot
  follows the card. The history is the stock's period (its **Timeframe**, [S-2778], what the chart's span was: a setting)
  or the rate's 90 days.
- **[S-17703]** **The graph** (`StockLayout.Graph`): the period's closes (a stock, its extended bars among them where they
  are asked for) or the pair's days (a rate), oldest first, on the Values scale (`ItemGraphScale.Values`: the drawn values'
  own low to their high, a flat history a level line), spanning the plot, the newest at its right edge; in its
  change's colour ([S-20690]). A gap is left out;
  no history or a single value: the plot at its baseline, never no graph (WR-10). The chart looks (Area, Line, Candles;
  Simple, Detailed) and the High and low markers went with the charts: the item base's graph is its area line, Simple.
- **[S-20690]** **The graph's colour is the gain's or the loss's** (`StockLayout.GraphRole`; WR-168, owner, 2026-12-23: "stock
  chart should change the graph color depending on win or loss"): the line, the area's wash and the bars in Gain
  ([S-20691]) while the change is up, Critical while it is down, the accent while it is unchanged or unknown. *Reading, not
  his words:* win or loss is of the change the item itself states, the same number and sign, a held stock's too; so the
  colour and the number never disagree. A stock's change is over its timeframe, on the graph's own baseline ([S-2775]); a
  rate's is against the working day before ([S-5145]) while its graph is 90 days, so a rate down on the day over a rising
  90 days is Critical. The change's text keeps its roles ([S-1310]). (Test `StockTests.S20690_`.)
- **[S-20693]** **Its candles take the same two colours**, each by its own open and close: Gain rising, Critical falling
  ([S-20692]), whatever the change, so every graph type of the widget agrees. (Test `StockTests.S20693_`.)
- **[S-17704]** *(Replaced 2026-12-22 by [S-20090]..[S-20093]: the holding and the extended print were items of their own
  under the price.)*
- **[S-20090]** **A stock is one item in every style** (owner, 2026-12-22, WR-133: "the stock widget should show its holdings
  as the main entry and then the price somewhere smaller. it should not show two rows in any of the cases. it looks very bad.
  e.g. graph behind or graph below."): Row, Thin row, Tile, Graph behind and Graph below each draw the one item, with **Shares
  owned** set or not, with the extended print or not; the card is one item tall (60, 30, the tile's 100), with the plot under
  it in Graph below (120), and never two tiles side by side. A rate is one item too. (Tests `S20090_`.)
- **[S-20091]** **A held stock's item** (`StockLayout.Holding`): the lead and the name are the price's (the logo or the markets
  glyph, "MSFT"); at its end what the shares are worth, to the cent, over the worth's currency ("4,202.70 USD"); under the
  name, smaller, the price and its move ("420.27 · +1.51%"), then the session where **Market hours** asks for it. The move is
  the percentage, which is the price's and the holding's alike; Critical on a fall, the whole line, as every item's. The price
  names its unit only where the worth is counted in another ("412.34 GBp" beside pounds, [S-2776]). How many are held ("10
  held") and how much money they moved ("+62.52") are on the hover. The line is held whole, as a price cut short reads as
  another: a new card is every single item's 300 (WR-19), its least too; with the session or the extended print in the line
  the card is as much wider as they take. No quote: the price's "--" and why ([S-1311]). (Tests `S20091_`.)
- **[S-20092]** **Thin row and Tile keep the price alone** (`StockLayout.IsBrief`): one line of 30, and the tile's 110, have no
  room for a detail beside a reading (as the single metrics', [S-19844]). A held stock there is its name, the price (Critical
  while it falls) and the worth at the end; the percentage, the session and the extended print are on the hover. Without shares
  owned they keep the change (and the session asked for) as before, the extended print on the hover. (Tests `S20092_`.)
- **[S-20093]** **The extended print ends the line** in the session's place ([S-1308]): "+1.51% · After hours 412.10", a held
  stock's "420.27 · +1.51% · After hours 412.10"; its time and its move from the close are on the hover ("16:42 · −0.36%"). No
  print now: nothing is said of it. (Tests `S20093_`.)
- **[S-20094]** **A held stock at a moment pointed at** ([S-17707]): what the shares were worth then at its end, the price then
  and the moment its line ("412.00 · 14:35"). (Tests `S20094_`.)
- **[S-17705]** **Two widgets in the gallery** (`WidgetPreset`, as the drive's): `stock/stock` **Stock** (the stock glyph,
  "A stock's or a coin's price and its history") and `stock/exchangeRate` **Exchange rate** (the currency glyph, the ECB's
  line); search finds each by its own words. The Markets tab shows both at the item's size and the stock once more in
  Graph below; the ready-made groups "Stocks" and "Exchange rates" are each that preset in Graph below under its header.
  (Tests `S17705_`.)
- **[S-17706]** *(Removed 2026-12-08: the kinds `exchangeRate`, `stockHistory` and `exchangeHistory`, their module projects,
  and the price panel `PriceChart` only they drew; no load conversion: the app is unreleased. Their tags [S-11150],
  [S-11151], [S-11155]..[S-11157], [S-11165]..[S-11167], [S-6167], [S-6168] are retired by [S-17700]..[S-17705].)*
- **[S-17707]** **Its moments** ([S-11910], [S-11912]; `StockView.Links.cs`): in a graph style the pointer over the card
  is the moment of the sample nearest across it (`LinkInstants.IndexAt`: a stock's bar, a rate's day at its noon),
  published on `HoveredInstant` with the symbol or the pair as its subject (`stock/MSFT`, `rate/CHF/EUR`) while the pointer
  is there; a moment of the same subject pointed at elsewhere puts the item at it: the value then at its end, the
  moment its line (secondary; a held stock's, [S-20094]), live again when the pointer goes. The item base's graph draws no hairline.
- **[S-17708]** **A company's logo as the lead** (owner, 2026-12-08: "for the stock like msft you should try to show the
  image of the company / logo if this is available via the api that we use"): Yahoo's chart answer names no logo, its
  symbol search does (`v1/finance/search` with `enableLogoUrl=true`, the hit that is the symbol itself, its `logoUrl`,
  "https://s.yimg.com/lb/brands/150x150_microsoft.png"; the quote and summary endpoints want a session crumb and are not
  used). A listed symbol's quote asks it beside its chart, the address held a day (six hours when there is none) app-wide
  (`QuoteLogos`), and carries it as `TickerQuote.Logo` only when it is an https address on Yahoo's image host (`yimg.com`
  or under it, default port, no user info: `StockLogos.Parse`); anything else is no logo, said in the log. The picture
  comes through the same web layer once a session (`IWidgetHost.Quotes.LogoAsync`, at most 256 KB, a bitmap by its magic
  number) and stands as the price's lead, round, at the lead's side, as a person's monogram does. The markets glyph stands
  until it is in, and for good with no logo: none sent (most shares outside a few large companies, every ETF, index,
  currency, future and coin), not yet loaded, failed, a rate, and every
  preview and render (`StockLayout.Logo`: a preview asks the network for nothing). (Tests `StockLogoTests.S17708_`,
  `StockTests.S17708_`.)

## A stock

- **[S-1307]** Stocks symbol search on the properties menu (classic `SymbolSearch.tsx`, S-38): the
  Symbol line's search ([S-3722]) asks Yahoo `v1/finance/search` and CoinGecko `search` together after a 300 ms
  typing pause (the previous search abandoned), keeps only chartable kinds (EQUITY, ETF, MUTUALFUND,
  INDEX, CURRENCY, FUTURE), at most 8 per service, alternating, 12 in all; each line says name,
  symbol, exchange and class. A pick sets symbol, market and name; typed text that is a plausible symbol
  is offered first as "Use “…”", a listed symbol ([S-3790]); text no symbol has is said to be one in
  place of the answers, never stripped. The chosen symbol is at the line's end. A failing service
  contributes nothing (logged); when neither answers (blocked where the user is, offline: issue 187)
  a note under the typed symbol says why (`MarketSearch.Unanswered`), never "no matches".
- **[S-1308]** Extended hours (classic S-34/S-35, `ShowExtendedHours`, off): listed symbols on the
  1-day and 5-day charts ask `includePrePost=true` (part of the cache key). The last pre-market /
  after-hours print against the regular close ends the item's line ([S-20093]: "After hours 412.10"; its time and its
  change on the hover), never an item of its own ([S-20090]): pre-market
  before the bell, after hours after it, the latest of the two while closed; the session is then not said again. Timestamps are kept paired with closes (nulls drop both halves; out-of-order series are sorted).
- **[S-1310]** The colours are roles, not settings (family decision 2026-10-29, [S-6706]): a rise and an unchanged price
  are secondary in the change's text, a fall is Critical; the graph's colour is [S-20690]. (The chart's High and low
  markers went with the chart, [S-17703].)
- **[S-1311]** Without shares owned ([S-20091]) the price is the item ([S-17701], `StockLayout.Price`): the markets glyph; what it is the price of as its
  name, a listed symbol by its ticker ("MSFT", the instrument's name on the hover) and a coin by its name from the search
  pick ([S-12481]: no card has a header to name it); the signed change as its line, with **Market hours** on ([S-11800],
  off by default, not for a coin) the market's session after it ("+1.51% · Market closed"; [S-1309]: the card's tooltip
  names the exchange's zone); the price over its currency at its end. The session is told every minute on the shared ticker
  (render only). **Refresh** in the card menu, with the quote's age; a failed refresh under the price on screen is the
  status's problem glyph over its top end ([S-7042], [S-12481]). No quote: the face stays, "--" at its end and why its line
  ([S-12813]): "“X” is not a symbol" for a refused symbol, "No quote for that symbol" for an empty answer, else the fetch's
  own sentence (the SDK's `StockQuoteLines.Caption`), nothing while not set up (the card's Set up row says it); the same with
  shares owned.
- **[S-2770]** Stocks is concise ([S-666], user decision): the name, the price, its change, the session,
  the holding's worth ([S-20091], only when set), the extended-hours print ([S-1308], off by default) and the period's history in a
  graph style. No facts (previous close, ranges, volume, exchange) and no range chips: the period is the **Timeframe**
  line ([S-2778]).
- **[S-11160]** *(Retired by [S-17700]: the price is one subject of the Stocks widget, its chart its graph styles.)*
- **[S-11161]** *(Retired by [S-17701], now by [S-20090]: a stock is one item.)*
- **[S-2778]** Its options are all on the properties menu ([S-3719]); it has no settings page: after **Shows** ([S-17700])
  what it quotes: **Symbol** (the search of [S-1307]; the line Set up opens: until a symbol is chosen the card's Set up row
  says "Choose a symbol", [S-1862]) and **Shares owned** ([S-2776]); after a divider the time it covers: **Timeframe** (a slider with its steps, root [S-20392]: 1
  day … 10 years: the change's baseline and the graph's span), **Extended hours** (only a listed symbol over one or five
  days, [S-1308]); **Market hours** (the session's line, [S-1311]) is its part `marketState`, hidden on a new card, in the
  Details card under the looks ([S-19003]; not offered for a coin). How often the markets are asked is the
  Refresh line, one value for every stock widget (root [S-20660]). Under Style its five choices ([S-17702],
  [S-18686]: the three bases and the two graphs).
  (Tests `StockMenuTests`.)
- **[S-6165]**, **[S-6166]** *(Retired by [S-11160], now by [S-17702]: the styles are the readings' three.)*
- **[S-2776]** **Shares owned** (`StockConfig.SharesOwned`, per widget, a line on its properties menu
  asked beside it, [S-3721]; user request: "put in an amount that you own"). Typed in the language's decimals: one
  separator, the language's, or a point where a point is not the language's grouping (German
  refuses "1.000" rather than guess a thousand or one); no sign, no grouping, no exponent, at most
  10^12; kept to 8 decimals (`StockHolding.TryParse`). It is a number box ([S-20466]): − and + a share at a time, a typed amount kept to
  its decimals; anything else is put back to the last good value. Empty or 0 is no
  holding (null, not shown). At load a negative, non-finite or too-large amount is repaired to none
  and logged; 0 to none silently. The worth is amount × price in the quote's currency, never
  converted, to the cent; a price in hundredths is counted in the whole currency (GBp/GBX → GBP,
  ZAc → ZAR, ILA → ILS) (`StockHolding.Worth`). Its move is amount × (price − the change's baseline,
  [S-2775]), so its sign is always the percent's: the day's move on the default 1-day period
  (`StockHolding.Change`).
- **[S-2777]** *(Replaced 2026-12-22 by [S-20091]: the holding was an item under the price.)* Its words stay on the held stock's
  hover: the amount held ("10 held") and the signed move ("+62.52"). Numbers through `LocaleFormat`.
- **[S-2039]** A click on the card ([S-2000]) opens the symbol's own page: Yahoo Finance's quote
  (`https://finance.yahoo.com/quote/<symbol>/`) for a listed symbol, CoinGecko's coin page
  (`https://www.coingecko.com/en/coins/<id>`) for a coin; nothing with no symbol, nothing for a rate
  (`StockModule.Opens`).

## An exchange rate

- **[S-5140]** The ECB's euro reference rate of **one pair** (user decision; several pairs are several
  widgets): what one unit of the base buys of the quote. Works out of the box (no setup).
- **[S-5143]** The base is empty by default, meaning the Windows region's currency
  (`GetUserDefaultGeoName` → `RegionCurrency`, read with the regional format on every state change):
  CHF for Switzerland and Liechtenstein, USD for the US, the euro for the euro area and anywhere
  unmapped. The quote is empty by default, meaning the euro, or the dollar for a euro base
  (`ExchangeRules.DefaultQuote`); a quote that is the base itself is that default too
  (`ExchangePairs.EffectiveQuote`).
- **[S-5144]** Repair at load: a base or quote that is not a published code follows its default,
  said; a published one is upper-cased (`ExchangePairs.Repair`).
- **[S-20746]** **The way it goes** (`StockLayout`, WR-157): a price that is down leads with the falling line in Critical
  (`Glyphs.MarketDown`), as the lead may stand beside the figure alone; the least cards end in the figure (root [S-20607]). Tests
  `StockTests.S20746_`.
- **[S-5146]** The rate is the item ([S-17701], `StockLayout.Rate`): the exchange glyph, the pair as its name ("EUR per
  CHF"), the day change as its line ("+0.21%"; no earlier day: the rate's day, "ECB, 5 December") and the rate over the
  quote currency at its end. No table yet, or the latest day lacking either code: the face stays, "--" at its end and the
  fetch's sentence (or "Not published") its line ([S-12813]). The rate's day is on its hover ("Reference rates of … from
  the European Central Bank", [S-12481]), and the status's problem glyph stands over the top end while the table on screen
  is one the last refresh could not improve on ([S-7042]).
- **[S-5147]** One `RatesInterest` for all exchange rates; asked every three hours, no setting
  (`OnlineCadence.Rates`): the ECB publishes once per working day around 16:00 CET.
- **[S-5148]** Its options are all on the properties menu ([S-3719], user request 2026-10-19; the SDK's
  `ExchangePairLines`); it has no settings page. After **Shows** ([S-17700]): **Base currency** (Windows region first,
  naming it) and **Currency** (the default first, naming it), each a search ([S-3722]) over the published codes that start
  with what is typed, the one that holds with the dot; then the source's credit as a note. (Tests `StockRateMenuTests`.)

Needs a live pass: the widget against the real services (a listed symbol through a session and its extended hours, a
coin, an ECB publication day and a weekend), the symbol search, the pointer's moments over a graph, offline with a
restored shelf, and the Windows region read (`GetUserDefaultGeoName`) in the packaged build.
