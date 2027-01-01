# Stocks (OFF-E, ONLINE-2)

The module `stock` ([S-6911]): a stock's or a coin's **price**, or a currency pair's **exchange rate**, in
one arrangement for every size, offered as two widgets, **Stock** and **Exchange rate** (its presets, [S-17705]). Until 2026-12-08 these were four
kinds: `stock`, `exchangeRate` and their charts `stockHistory` ("Stock chart") and `exchangeHistory` ("Rate history"); the
owner, that day: "the stock and exchange rate widget should be unified into one, and the stock chart and rate history should
be removed (as they are integrated into the stocks widget now)". Its tags are this file's alone; the root `SPEC.md` holds
the host's sections and what the host and the widget share (Feed, stocks and the web widgets: the stored quotes [S-1300],
the exchange's clock [S-1309], one baseline for the colour, the change and the line [S-2775], in the SDK's `MarketQuote`,
`TickerQuote` and `ExchangeTime`; Air quality, rain and exchange rates: the ECB document's wire [S-5141], the published
codes [S-5142] and the cross rates [S-5145] in the SDK's `ExchangeRates.cs`, the stale rule [S-5160], the offline shelf
[S-5161]; the online widgets' state row [S-6734]; the background web sync [S-2663]; the market cadence [S-3780]).

Owning files: everything in this folder: `StockModule.cs` (descriptor, its two presets, its size, view factory, menu lines, JSON
context), `StockConfig.cs` (what it shows, its title bar and its graph's type, over the SDK's `StockQuoteConfig`: the instrument and
its period; the pair an `IExchangePair`), `StockFacts.cs` (what it says, pure, as a system widget's `MeterFacts`), `StockHistory.cs` (what its graph
draws, its candles, and what the pointer is on, pure),
`StockView.cs` (the quote through `IWidgetHost.Quotes`, the rates table through `IWidgetHost.Rates`, the SDK's `SkyFeed`, on the
SDK's `MeterFrame`), `StockView.Bar.cs` (the title bar's words and logo), `StockView.Links.cs` (its
moments), `StockHolding.cs` (shares owned), `StockCurrency.cs` (the currency shown), `StockMenu.cs` (its lines: what it shows, then the SDK's `StockQuoteLines` for the symbol
and the period or the SDK's `ExchangePairLines` for the pair; the holding its own), `Preview/` (`--state
sample|falling|stale|held|extended|opens|closes|offline`: the SDK's `SampleQuote` and `SampleRates`), `Localization/Locales/` (its
own `StockStr`; the symbol's, the period's, the pair's and the phases' words in the SDK's `stocks` and `rates` areas). Tests:
`Tests/` (run by `tests/Themia.Modules.Tests`); the quote rules' and the document's own tests stay Core's (`StockWidgetTests`,
`MarketQuoteTests`, `OnlineWidgetsTests`).

## What it shows

- **[S-17700]** **One widget, a stock or an exchange rate** (`StockConfig.Shows`: `stock`, the default, or `exchangeRate`).
  Its page starts with **Shows** (Stock, Exchange rate); under it only that subject's own lines (a stock's [S-2778], a
  rate's [S-5148]); the other subject's settings stay in the config for when it is shown again. Only the subject asks
  anything of the sync: a stock its quote (`QuoteInterest`, none without a symbol), a rate the one rates table
  (`RatesInterest`, [S-5147]); a stock waits for its symbol (Set up: "Choose a symbol"), a rate needs no setup ([S-5140]).
  A group's page sets a stock's symbol and period (`stockSymbol`, `stockTimeframe`) and a rate's pair (`exchangePair`), each
  only on the widgets showing that subject (`IOffersShared`). A click opens a stock's page ([S-2039]); a rate opens nothing.
  An unknown subject is repaired to a stock, logged. (Tests `StockTests.S17700_`, `StockRateMenuTests.S17700_`.)
- **[S-17701]** *(Replaced 2026-12-23 by [S-21100]..[S-21124]: the readings' item; the widget has its own arrangement, WR-171.)*
- **[S-17702]** **One design, and a graph type** (2026-12-25, WR-191; `IChartLooks`): **Candles**, the default (owner, 2026-12-25: "the stock
  widget should have a candlestick graph, not bar chart as default"), **Bars**, **Area** and **Line** (WR-198, root [S-22966]). A stock, a coin and a rate are offered
  the same four and start with candles (owner, 2026-12-26: "the stock widgets should only be shown with the candlestick chart, same goes for the exchange rate
  widget"). (Tests `S17702_`.)
- **[S-23966]** **The candles of a history of prices alone** (`StockHistory.Made`: a pair's one reference rate a day, a coin's prices, a listed symbol the service sends
  no open, high and low for). A candle is a period of several prices: it opens at the last price before the period (the first at the history's first, or at the
  close the change counts from), closes at its own last and reaches the highest and lowest of them all. So nothing is invented, no move between two periods is left out, and the
  candles together are the change in the title bar. The period is the shortest of 15 and 30 minutes, 1, 2, 4, 8 and 12 hours, a day, a week (from Monday) and four weeks that holds
  about four prices or more and makes at most 100 candles: a rate's 90 days are 13 or 14 weeks, a coin's day half hours, its month 8 hours, its year weeks. The one under way is
  a candle so far. (Tests `S23966_`.)
- **[S-23968]** **A history too short for periods**, under seven prices, has a candle a price: its body the move from the price before, no wick. One price: no graph. (Test `S23968_`.)
- **[S-17703]** *(Replaced 2026-12-23 by [S-21104] and [S-21121]: the item base's graph.)*
- **[S-20690]** **The graph's colour is the gain's or the loss's** (WR-168, owner, 2026-12-23: "stock chart should change the graph
  color depending on win or loss"): the bars, or the area and its line, take the colour of the change in the title bar
  (`StockFactRules.RoleOf`): Gain ([S-20691]) up, Critical down, secondary where it reads 0.00% or is unknown. The change is over
  the same span as the graph, on its own baseline ([S-2775]), a rate's too ([S-21109]), so the colour, the number and the line never
  disagree. (Test `S21103_`.)
- **[S-20693]** **Its candles take the same two colours**, each by its own open and close: Gain rising, Critical falling
  ([S-20692]), whatever the change, a rate that hardly moved too.
- **[S-17704]** *(Replaced 2026-12-22 by [S-20090]..[S-20093]: the holding and the extended print were items of their own
  under the price.)*
- **[S-20090]** **Never two rows that say the same** (owner, 2026-12-22, WR-133: "the stock widget should show its holdings as the
  main entry and then the price somewhere smaller. it should not show two rows in any of the cases."): with **Shares owned** set the title
  bar's figure is what they are worth, and one share's price stands smaller before it ([S-22630]).
- **[S-20091]** *(Replaced 2026-12-23 by [S-21101].)* A price quoted in pence is in pounds already, the worth's own currency (root
  [S-20920]; test `S20091_`).
- **[S-20093]** **The print outside the hours** ([S-1308]) is on the hover: "After hours 412.10 USD" with its time and its move from the
  close. (Test `S20093_`.)
- **[S-20094]** *(Replaced 2026-12-23 by [S-21110].)*
- **[S-17705]** **Two widgets in the gallery** (`WidgetPreset`, as the drive's): `stock/stock` **Stock** (the stock glyph,
  "A stock's or a coin's price and its history") and `stock/exchangeRate` **Exchange rate** (the currency glyph, the ECB's
  line); search finds each by its own words. The Markets tab shows both at a new card's size, as rows and as small cards; the
  ready-made groups "Stocks" and "Exchange rates" are each that preset at a new card's size under its header.
  (Tests `S17705_`.)
- **[S-17706]** *(Removed 2026-12-08: the kinds `exchangeRate`, `stockHistory` and `exchangeHistory`, their module projects,
  and the price panel `PriceChart` only they drew; a widget of 1.0.1 of one of them becomes a Stock, root [S-24054]. Their tags [S-11150],
  [S-11151], [S-11155]..[S-11157], [S-11165]..[S-11167], [S-6167], [S-6168] are retired by [S-17700]..[S-17705].)*
- **[S-17707]** **Its moments** ([S-11910], [S-11912]; `StockView.Links.cs`): where the card draws its graph the pointer
  over it is the moment of what is under it ([S-23967]: a stock's bar, a rate's day at its noon, a made candle's close),
  published on `HoveredInstant` with the symbol or the pair as its subject (`stock/MSFT`, `rate/CHF/EUR`) while the pointer
  is there, with the day it is on ([S-24530]); a moment of the same subject pointed at elsewhere puts the card at it ([S-21110]), live again when the pointer goes.
  The graph draws no hairline.
- **[S-23967]** **What is pointed at is named as what it is** (`StockHistory`): a bar and a candle have each their own part of the width, a line's points are the nearest. A made
  candle's figure is its close, its caption the period from its first price to its last: "Dec 14 – Dec 18", inside a day "Today, 14:00 – 14:25". A moment pointed
  at on another card puts this one at the candle that holds it, never at a nearer one beside. (Tests `S23967_`.)
- **[S-17708]** **A company's logo in the title bar** (owner, 2026-12-08: "for the stock like msft you should try to show the
  image of the company / logo if this is available via the api that we use"): Yahoo's chart answer names no logo, its
  symbol search does (`v1/finance/search` with `enableLogoUrl=true`, the hit that is the symbol itself, its `logoUrl`,
  "https://s.yimg.com/lb/brands/150x150_microsoft.png"; the quote and summary endpoints want a session crumb and are not
  used). A listed symbol's quote asks it beside its chart, the address held a day (six hours when there is none) app-wide
  (`QuoteLogos`), and carries it as `TickerQuote.Logo` only when it is an https address on Yahoo's image host (`yimg.com`
  or under it, default port, no user info: `StockLogos.Parse`); anything else is no logo, said in the log. The picture
  comes through the same web layer once a session (`IWidgetHost.Quotes.LogoAsync`, at most 256 KB, a bitmap by its magic
  number) and stands round at 16 before the symbol in the title bar (`HeadView.Lead`), never larger and nowhere else. Nothing
  stands in its place until it is in, nor with no logo: none sent (most shares outside a few large companies, every ETF, index,
  currency, future and coin), failed, a rate, and every preview and render (a preview asks the network for nothing).
  (Tests `StockLogoTests.S17708_`.)

## What it says

- **[S-21101]** **The facts** (`StockFactRules`, a `MeterFacts`: a system widget's one figure). The figure is the price with its currency
  ([S-23960]), or with **Shares owned** what they are worth to the cent, the price then the smaller detail; a rate's is what one of the base buys. In a
  narrow title bar it is rounded ("4,186 USD", "152k USD"). It is always primary; only the change and the graph have a colour. The hover holds everything
  else: the company, the worth in its currency, the shares, the price, the move with its money and its span, the session with
  the exchange's zone, a rate the other way round. (Tests `S21101_`.)
- **[S-21103]** **The change** in the title bar is the percentage alone, signed with a true minus, in Gain up and Critical down, secondary
  where it reads 0.00%. The span it is over ("today", "yesterday", "Friday", a date after six days, "in 3 months"; a coin's day is 24 hours) and the
  money it moved are on the hover, as the app writes them everywhere (`LocaleFormat`). (Tests `S21103_`.)
- **[S-21104]** **The history** is the timeframe's closes, oldest first, or the pair's days ([S-22631]), as candles their periods ([S-23966]); fewer than two: no graph. Its
  prices and times stand beside and under it ([S-24230]). (Tests `S21104_`.)
- **[S-24230]** **The graph says its prices and its times** (`MeterTrend.Axis`, `TrendAxes`, drawn by `MeterTrendView`; owner, 2026-12-26: "for graphs it is hard to understand
  their values, right now they are basically all just sparklines, for the stock graphs try to add pricing information into the graph as well and also time
  information. just for the stock graph for now."). In candles, bars, area and line, for a stock, a coin and a rate, with the title bar and without. For this widget alone it takes the place of
  "nothing is written on a graph" (WR-187, WR-191, root [S-22608]); every other graph stays as it was. All in the family's caption type and secondary colour, in a column at the graph's right and a line under it, so
  no text is over a candle or another text; the pointer's moment ([S-17707]) is read over the graph without them. It is no setting. (Tests `TrendAxesTests.S24230_`.)
- **[S-24231]** **The prices** are round ones at even steps (1, 2 or 5 times a power of ten), each on a faint line across the graph, a line and a half apart or more, six at most; near the
  graph's top or foot the text stands up to 4 off its line, so it is never cut. Where a low graph
  would have one alone, steps of 2.5 and 4 stand in. They are in the currency the title bar says ([S-23961]), round there, with no decimals for whole steps, else two or what the step needs. Without a title bar the newest price is
  among them, at its height, exact and in the change's colour, and takes the place of a round one it would touch; with one the bar says it already. (Tests `S24231_`.)
- **[S-24232]** **The times** stand each under the first bar of it, in the user's zone, two to six of them: hours of a day ("4 PM", "16:00"), weekdays of five days, dates of a
  month, months up to two years with January as its year, years beyond. The shortest of them whose names have 16 between them is taken. (Tests `S24232_`.)
- **[S-24233]** **In a small card the graph stays**: it keeps 96 by 40. Too low for both, the times go first; too narrow, the prices go too, and the card is the plain graph. (Tests `S24230_`, `S24233_`.)
- **[S-21111]** *(Removed 2026-12-25; owner: "you should not have a buy price for the stock widget": the buy price and the total gain.)*
- **[S-21112]** **The graph of live prices**: a bar the service sends without its open, high or low is a flat candle, the others stay candles; a
  trading day under way keeps the room of the bars still to come empty at its end ([S-22632]), so two bars are never two blocks. (Tests `S21112_`.)
- **[S-21106]** **No price or rate**: the title bar has the name alone and the body says why in one quiet line; no figure, no graph
  ([S-1311]). (Test `S21106_`.)
- **[S-21107]** **An old answer** while its refresh fails: the caution glyph and its age ("38 min ago") at the title bar's end, why on its
  hover; the graph and the change are dimmed, the change without its colour. (Test `S21108_`.)
- **[S-21108]** **The title bar** is the lists' own ([S-18800]; `IHeaded`, `HeadFrame` in the `MeterFrame`): the logo ([S-17708]), the symbol, a
  coin's name or the pair ("CHF to EUR", shorter "CHF/EUR"), the change after it, and at the bar's end the figure with its currency ([S-23960]). Rolled up it says the
  same. Hidden, or in a card too low or narrow for it, the graph stands alone with what it says itself ([S-24230]). (Test `S21108_`.)
- **[S-21109]** **A rate's change** is over the table's days (90), never the day's alone, which a reference rate barely moves; under 0.1 % there
  is none, the graph is secondary and the hover says "Same as 90 days ago". (Tests `S21109_`.)
- **[S-21110]** **A moment pointed at** ([S-17707]): the figure as it was then, the moment in the change's place, uncoloured, in the currency shown ([S-23962]); the graph keeps
  its colour. (Test `S21110_`.)

## Its currency

- **[S-23960]** **The change on the left, the price with its currency on the right** (owner, 2026-12-25: "the stock precentage gain should be on the left and
  all the way on the right should be the value with the currency shown as well"): the logo, the name, the change right after it; at the bar's end the
  figure and the ISO code, "418.62 USD", as the app writes every sum (`StockHolding.Sum`), the code small and secondary as every unit. A rate's
  the same, "1.0675 EUR". The figure stands in the room of its widest before the code, so nothing moves with a value ([S-22613]). First to go in a narrow bar:
  the one share's price, then the figure's decimals, the change, an old answer's age, the chevron, the name's letters, the name; the figure and its code stand to the end (`MeterFacts.Lasts`, root [S-23965]). A card too low
  for a title bar has the same line, name and change, then the figure. With the title bar hidden the card is the graph alone, the newest price beside it ([S-24231]). (Test `S21108_S23960_`.)
- **[S-23961]** **Currency** (`StockConfig.Currency`, on a stock's page; a rate has none, its pair is its own): the stock's own (the default) or one the ECB
  publishes, by the search of a rate's pair ([S-5148]). The current figure alone is converted, at the latest reference rate (`StockCurrency`, a cross rate, root
  [S-5145]); the graph's course and the percentage stay as they are, the prices beside it being that same remapping ([S-24231]) (owner: "it should just do a simple remapping of the current value, no historical remapping
  needed"). A converted price has the decimals of its size, not the venue's. An unpublished code in a file goes to the stock's own, logged. (Tests `StockCurrencyTests.S23961_`.)
- **[S-23962]** **One currency in the title bar, the stock's own on the hover.** What the shares are worth, one share's price and a moment pointed at
  ([S-21110]) are all in the chosen currency at today's one rate, so no two figures differ in currency; a moment's is what that price would be today, never what it
  was in that currency then. The hover says every sum in the stock's own currency, then the rate used and its day ("1 USD = 0.8039 CHF"). (Tests `S23962_`.)
- **[S-23963]** **No rate, its own currency**: no table yet, or the latest day lacking either currency (one the ECB does not publish). The figure stands
  in the stock's own, with that code: never a number without a rate, never "--" for it. A coin is quoted in dollars and is converted as any stock. (Tests `S23963_`.)
- **[S-23964]** The one rates table ([S-5147]) is asked for only by a rate and by a stock with a currency chosen (`StockConfig.WantsRates`). (Tests `S23964_`.)

## Where it stands

- **[S-21100]** **A new card is 300 x 130**, a stock's and a rate's alike, whatever it holds; 100 tall with the title bar hidden.
  (Test `S21100_`.)
- **[S-21120]**..**[S-21129]** *(Retired 2026-12-25, WR-191: the widget's own arrangement, its panel, ladder, dots, dashed line, named facts and plates. It
  stands on the system widgets' card: SPEC METERCARD, [S-22600]..[S-22613], [S-22630], [S-22631].)*

## A stock

- **[S-1307]** Stocks symbol search on the properties menu (classic `SymbolSearch.tsx`, S-38): the
  Symbol line's search ([S-3722]) asks Yahoo `v1/finance/search` and CoinGecko `search` together after a 300 ms
  typing pause (the previous search abandoned), keeps only chartable kinds (EQUITY, ETF, MUTUALFUND,
  INDEX, CURRENCY, FUTURE), at most 8 per service, alternating, 12 in all; each line says name,
  symbol, exchange and class. Nothing typed shows the well-known ones as tiles and asks no service (root [S-24522]). A currency pair typed by its codes ("eur/chf") stands first without a service (root [S-24513]), and so does a metal by its code ("XAU/USD": root [S-24897], issue 116). A pick sets symbol, market and name; typed text that is a plausible symbol
  is offered first as "Use “…”", a listed symbol ([S-3790]); text no symbol has is said to be one in
  place of the answers, never stripped. The chosen symbol is at the line's end. A failing service
  contributes nothing (logged); when neither answers (blocked where the user is, offline: issue 187)
  a note under the typed symbol says why (`MarketSearch.Unanswered`), never "no matches".
- **[S-1308]** Extended hours (classic S-34/S-35, `ShowExtendedHours`, off): listed symbols on the
  1-day and 5-day charts ask `includePrePost=true` (part of the cache key). The last pre-market /
  after-hours print against the regular close is on the hover ([S-20093]): pre-market
  before the bell, after hours after it, the latest of the two while closed. Timestamps are kept paired with closes (nulls drop both halves; out-of-order series are sorted).
- **[S-1310]** The colours are roles, not settings (family decision 2026-10-29, [S-6706]): the change's text and the graph are Gain up
  and Critical down ([S-21103], [S-20690]; until 2026-12-23 a rise was secondary in the text); every other text is primary,
  secondary or tertiary.
- **[S-1311]** What it is the price of: a listed symbol by its ticker ("MSFT"), a coin by its name from the search pick ([S-12481]).
  **Refresh** in the card menu, with the quote's age. No quote: "--" and why ([S-12813], [S-21106]): "“X” is not a
  symbol" for a refused symbol, "No quote for that symbol" for an empty answer, else the fetch's own sentence (the SDK's
  `StockQuoteLines.Caption`), nothing while not set up (the card's Set up covers it); a service that failed with nothing held is the
  message with Retry ([S-18673]).
- **[S-2770]** A small card is concise ([S-666], user decision): the headline, its change and the history. A larger one adds what the
  same answer already holds ([S-21121], [S-21122]; 2026-12-23): the highest and lowest, what the change counts from, the hours, the
  last trade. No volume, no ratios, no range chips: the period is the **Timeframe** line ([S-2778]).
- **[S-2778]** Its options are all on the properties menu ([S-3719]); it has no settings page: after **Shows** ([S-17700])
  what it quotes: **Symbol** (the search of [S-1307]; the line Set up opens: until a symbol is chosen the card's Set up row
  says "Choose a symbol", [S-1862]) **Shares owned** ([S-2776]) and **Currency** ([S-23961]); after a divider the time it covers: **Timeframe** (a slider with its steps, root [S-20392]: 1
  day … 10 years: the change's baseline and the graph's span), **Extended hours** (only a listed symbol over one or five
  days, [S-1308]); **Market hours** (the market's state, [S-1311]) is its part `marketState`, shown on a new card, in the
  Details card under the looks ([S-19003]; not offered for a coin). How often the markets are asked is the
  Refresh line, one value for every stock widget (root [S-20660]). On its Layout tab: the title bar's lines and **Graph type**
  ([S-17702]).
  (Tests `StockMenuTests`.)
- **[S-6165]**, **[S-6166]** *(Retired by [S-11160], now by [S-17702].)*
- **[S-2776]** **Shares owned** (`StockConfig.SharesOwned`, per widget, a line on its properties menu
  asked beside it, [S-3721]; user request: "put in an amount that you own"). Typed in the language's decimals: one
  separator, the language's, or a point where a point is not the language's grouping (German
  refuses "1.000" rather than guess a thousand or one); no sign, no grouping, no exponent, at most
  10^12; kept to 8 decimals (`StockHolding.TryParse`). It is a number box ([S-20466]): − and + a share at a time, a typed amount kept to
  its decimals; anything else is put back to the last good value. Empty or 0 is no
  holding (null, not shown). At load a negative, non-finite or too-large amount is repaired to none
  and logged; 0 to none silently. The worth is amount × price in the quote's currency
  to the cent, shown in the chosen one ([S-23962]) (`StockHolding.Worth`); the quote is in the whole currency whatever its venue
  quotes in (root [S-20920]). Its move is amount × (price − the change's baseline,
  [S-2775]), so its sign is always the percent's: the day's move on the default 1-day period
  (`StockHolding.Change`).
- **[S-2777]** The holding's words on the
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
- **[S-20746]** *(Replaced 2026-12-23 by [S-21103]: no glyph leads the price; the least card's figure is the change in the direction's
  colour.)*
- **[S-5146]** The rate's words are [S-21101] and [S-21109]. No table yet, or the latest day lacking either code: "--" and the fetch's
  sentence (or "Not published", [S-12813]). The rate's day is at the title bar's end and on its hover ("Reference rates of … from
  the European Central Bank", [S-12481]).
- **[S-5147]** One `RatesInterest` for all exchange rates; asked every three hours, no setting
  (`OnlineCadence.Rates`): the ECB publishes once per working day around 16:00 CET.
- **[S-5148]** Its options are all on the properties menu ([S-3719], user request 2026-10-19; the SDK's
  `ExchangePairLines`); it has no settings page. After **Shows** ([S-17700]): **Base currency** (Windows region first,
  naming it) and **Currency** (the default first, naming it), each a search ([S-3722]) over the published currencies (root [S-24511]), the one that holds with the dot. The default stands
  there while nothing is typed, over the quick picks: common pairs for the base, currencies for the price (root [S-24520], [S-24521]); typed, the currencies found stand alone, so Enter takes the first of them. A whole pair typed in either line is picked whole (root [S-24513]).
  The other line's currency picked turns the pair round (root [S-24514]). (Tests `StockRateMenuTests`.)

Needs a live pass: the widget against the real services (a listed symbol through a session and its extended hours, a
coin, an ECB publication day and a weekend), the symbol search, the pointer's moments over a graph, offline with a
restored shelf, and the Windows region read (`GetUserDefaultGeoName`) in the packaged build.
