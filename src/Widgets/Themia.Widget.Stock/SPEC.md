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
its period; the pair an `IExchangePair`), `StockFacts.cs` (what it says, pure), `StockForms.cs` (where it stands at a size, pure),
`StockView.cs` (the quote through `IWidgetHost.Quotes`, the rates table through `IWidgetHost.Rates`, the SDK's `SkyFeed`, under the
SDK's `HeadFrame`), `StockFace.cs` (the plan drawn), `StockView.Bar.cs` (the title bar's words and logo), `StockView.Links.cs` (its
moments), `StockHolding.cs` (shares owned), `StockMenu.cs` (its lines: what it shows, then the SDK's `StockQuoteLines` for the symbol
and the period or the SDK's `ExchangePairLines` for the pair; the holding and the market's hours its own), `Preview/` (`--state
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
- **[S-17702]** **One design, no style** (2026-12-23, WR-172: the row, the thin row, the tile and the two graph styles went, and the
  Style line with them). What stays is **Graph type** (`IChartLooks`): **Line**, the default, drawn with its wash, and **Candles**.
  A saved graph of a type that is gone is the line, said in the log; everything else saved is kept. Candles need each bar's open,
  high, low and close: a coin's and a rate's history has none and is the line. (Tests `S17702_`.)
- **[S-17703]** *(Replaced 2026-12-23 by [S-21104] and [S-21121]: the item base's graph.)*
- **[S-20690]** **The graph's colour is the gain's or the loss's** (WR-168, owner, 2026-12-23: "stock chart should change the graph
  color depending on win or loss"): the line, its wash and its two dots take the colour of the change written over them
  (`StockFactRules.RoleOf`): Gain ([S-20691]) up, Critical down, secondary where it reads 0.00% or is unknown. The change is over
  the same span as the graph, on its own baseline ([S-2775]), a rate's too ([S-21109]), so the colour, the number and the line never
  disagree. (Test `S21103_`.)
- **[S-20693]** **Its candles take the same two colours**, each by its own open and close: Gain rising, Critical falling
  ([S-20692]), whatever the change.
- **[S-17704]** *(Replaced 2026-12-22 by [S-20090]..[S-20093]: the holding and the extended print were items of their own
  under the price.)*
- **[S-20090]** **Never two rows that say the same** (owner, 2026-12-22, WR-133: "the stock widget should show its holdings as the
  main entry and then the price somewhere smaller. it should not show two rows in any of the cases."): with **Shares owned** set the
  headline is what they are worth and the price is a small fact beside the headline or under the change ("10 × 418.62", [S-21101]).
- **[S-20091]** *(Replaced 2026-12-23 by [S-21101].)* A price quoted in pence is in pounds already, the worth's own currency (root
  [S-20920]; test `S20091_`).
- **[S-20092]** *(Retired 2026-12-23 with the thin row and the tile.)*
- **[S-20093]** **The print outside the hours** ([S-1308]) stands in the title bar's end in the state's place ([S-21102]): "After hours
  412.10"; its time and its move from the close are on the hover. No print now: the state. (Test `S20093_`.)
- **[S-20094]** *(Replaced 2026-12-23 by [S-21110].)*
- **[S-17705]** **Two widgets in the gallery** (`WidgetPreset`, as the drive's): `stock/stock` **Stock** (the stock glyph,
  "A stock's or a coin's price and its history") and `stock/exchangeRate` **Exchange rate** (the currency glyph, the ECB's
  line); search finds each by its own words. The Markets tab shows both at a new card's size, as rows and as small cards; the
  ready-made groups "Stocks" and "Exchange rates" are each that preset at a new card's size under its header.
  (Tests `S17705_`.)
- **[S-17706]** *(Removed 2026-12-08: the kinds `exchangeRate`, `stockHistory` and `exchangeHistory`, their module projects,
  and the price panel `PriceChart` only they drew; no load conversion: the app is unreleased. Their tags [S-11150],
  [S-11151], [S-11155]..[S-11157], [S-11165]..[S-11167], [S-6167], [S-6168] are retired by [S-17700]..[S-17705].)*
- **[S-17707]** **Its moments** ([S-11910], [S-11912]; `StockView.Links.cs`): where the card draws its graph the pointer
  over it is the moment of the sample nearest across it (`LinkInstants.IndexAt`: a stock's bar, a rate's day at its noon),
  published on `HoveredInstant` with the symbol or the pair as its subject (`stock/MSFT`, `rate/CHF/EUR`) while the pointer
  is there; a moment of the same subject pointed at elsewhere puts the card at it ([S-21110]), live again when the pointer goes.
  The graph draws no hairline.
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

- **[S-21101]** **The facts** (`StockFacts`, `StockFactRules`: every number written before any size is known). The headline is the
  price in its currency, or with **Shares owned** what they are worth to the cent, and then how many and the price are the detail
  ("10 × 418.62"); a rate's is what one of the base buys, its detail the other way round ("1 EUR = 0.9367 CHF"). A narrow card's
  headline is rounded ("4,186", "152k"). The headline is always primary; only the change has a colour. The hover holds everything:
  the company, the worth, the shares, the price, the move, the session with the exchange's zone. (Tests `S21101_`.)
- **[S-21102]** **The market's state** at the title bar's end, in the user's own time: "Opens 3:30 PM" on a day it still opens,
  "Closes 10:00 PM" while it is open, "Closed" else; with **Extended hours** on the print outside them ([S-20093]). Only from the hours
  the source sends: none sent, nothing said. A coin has none. A rate says its day: "Rate of 22 Dec". Its words stand whole or not
  at all: the name is never cut for them. (Test `S21102_`.)
- **[S-21103]** **The change**: the money the holding moved, or one share without one, the percentage and the span it is over ("+62.27 ·
  +1.51% yesterday"), signed with a true minus, the percentage, the numbers, the times and "3 months ago" as the app writes them everywhere (`LocaleFormat`), in Gain up and Critical down, secondary where
  it reads 0.00%; the span always secondary. A day is named by the last trade's own day in the user's zone (today, yesterday,
  Friday, a date after six days), in the word where the change stands whole with it, else a weekday in its short form ("Fri"); yesterday and today have none, so one
  change has one word in every card and the last trade says the same one: today is the word from the first trade of a session on; a coin's day is 24 hours; a longer timeframe is its length ("in 3 months"). (Tests `S21103_`.)
- **[S-21104]** **The history**: the timeframe's closes, oldest first, or the pair's days; its highest and lowest with their times
  (under a worth the highest says once that it is one share's: "High 421.30 per share");
  what the change counts from ("Previous close 412.40", "3 months ago 398.10"): a day's only where the source sends the close before
  it, never its first bar; the times along the foot on full hours, days, months or years. Fewer than two bars: no graph. (Tests
  `S21104_`.)
- **[S-21105]** **The named facts** of a larger card: **Trading hours** and **Last trade**, each only where the source has it (a
  timeframe over five days has days, not trades; a coin has neither). (Test `S21105_`.)
- **[S-21111]** **Buy price** (`StockConfig.BuyPrice`, a number box under **Shares owned**, offered while there are some; read, kept and
  repaired as they are): what one share cost, in the price's own currency. It adds two named facts, first of all: **Total gain**, the
  sum and the percentage since, in the gain's or the loss's own colour whatever the day did, and **Bought at**, uncoloured. Without
  it neither stands. (Tests `S21111_`.)
- **[S-21106]** **No price or rate**: "--" in tertiary and why in the change's place, no graph, no fact ([S-1311]); the figure keeps a price's room, so the card has the form it has with one. (Test `S21106_`.)
- **[S-21107]** **An old answer** while its refresh fails: the caution glyph and its age ("38 min ago") at the title bar's end in the
  state's place, the glyph last, why on its hover. In the body, at every size, the price is secondary and the change one level dimmer in its own hue (0.7);
  without a bar the glyph stands there too, in the card's first line right after the symbol (with the bar hidden, after the headline), on a card and on none alike.
  It takes only room the card has left: the form, the words and their types are the fresh card's at every size, the symbol never goes for it, and where that line
  has no room the dimming alone says it. (Tests `S21107_`.)
- **[S-21108]** **The title bar** is the lists' own ([S-18800]; `IHeaded`, `HeadFrame`): the logo ([S-17708]), the symbol, a coin's
  name or the pair ("CHF to EUR"), under a worth the company after it in secondary where it fits whole (without shares the body says it,
  [S-21129]), the state at the end. In a narrow bar the state is said whole or leaves, a rate's day goes down to its date ("Dec 23"); never a
  number out of it. Rolled up it shows
  the headline. The body never repeats the name, with the bar hidden neither.
- **[S-21109]** **A rate's facts**: the change is over the table's days (90), never the day's alone, which a reference rate barely
  moves; under 0.1 % it is said to be about the same ("Same as 90 days ago", in a small card "Unchanged"), uncoloured. **Since** the working day before is a named fact, and what one of
  the base is in four other currencies (USD, EUR, GBP, JPY, CHF, SEK, the pair's own left out). (Tests `S21109_`.)
- **[S-21110]** **A moment pointed at** ([S-17707]): the headline as it was then, the moment in the change's place, the price then
  beside it where the headline is a worth; the graph keeps its colour. (Test `S21110_`.)

## Where it stands

- **[S-21100]** **A new card is 300 x 130**, a stock's and a rate's alike, whatever it holds; 100 tall with the title bar hidden.
  (Test `S21100_`.)
- **[S-21120]** **One arrangement** (`StockForms.Plan`: a box and the facts in, every part with its place and type out; WR-171). By the
  box alone, whatever the state and on a card and on none alike: **one figure** (under 50 wide), **one line** (under 50 high), **three short lines** (under 100 wide; the graph at the foot
  from 100 high), **a row** (under 100 high: the name and the detail, at every width the headline and the change under it at the end, a small
  line between them), **a small card** (under 130 high or 180 wide: name, headline, change, graph) and, under the title bar from 180 x 130, **the
  panel**: the headline at 28 with one more fact at its end on its baseline (what is held at which price, a rate the other way round, else the company), the
  change, the graph from edge to edge to the foot. Where that fact does not stand whole beside the headline, or named facts stand at the card's end, it has a line of its own under the
  change; in a card under 240 high, too low for that under 28, a long company is cut at the headline's end instead, and where 72 are not left for it, or it is what is
  held (never cut), the headline is at 20 over the line. The headline never falls in type as the card grows. Nothing is scaled: a part steps down to the
  next type, and what does not fit whole is left out. Every place is a whole DIP, no part stands over another, and a larger card
  never says less; walked over every size to 800 (tests `S21120_`). Lengths that hold text grow with Windows' text size. The title bar
  stands from 123 high and three short lines' graph from 95, so a new card and a small one keep them at a widget scale of 1.05.
- **[S-21121]** **The graph** is the shared chart: from 190 high its highest and lowest with a dot each (their times from 340 wide),
  from 280 high or 560 wide a dashed line at what the change counts from and the times along the foot (3, from 500 wide 5). Over a small row
  and beside the words of a wide, low card it is the line without its wash. In a larger card it is never lower, but for the title bar's 30 and for a
  named fact or a long company's own line that joined; from 560 wide it stands beside the words or under them, wherever it is larger. (Tests `S21121_`.)
- **[S-21122]** **A wide, low card has two columns**: the words' 240 from the inset, the graph's
  from 24 after them to the card's end. **The named facts** are the shared rows: at the end of a card from 560 wide and 260 high (higher where the graph would be smaller so), a rate's currencies always first, under the headline of one from
  340 high (a rate's currencies from 280, in two columns from 340 wide once every one stands whole in half the width), beside the graph of a wide, low one. No row takes the
  graph's last 96. In a narrow card a row takes its shorter words ("Hours", "Traded", "USD"); one with no room for those is left out whole. (Test `S21122_`.)
- **[S-21123]** **What a line and a row say is one ladder**, least first, each step all of the one before and one thing more: the name
  and the change to one decimal; the headline rounded; the headline whole; the change with its span, with its
  money; the currency. A card takes the highest step it holds, so growing never costs it anything; a line too low for the body's type
  says what the higher one says. In a row what is held and then the small line join only under the whole ladder, the company only where the line keeps its whole 120. The
  larger cards let the change go the same way back: its span's length, its money, its span, the type before the money. A long name
  goes down in type (the caption's, then 9, nothing between; the change beside it stays as large as in a smaller card) before it is cut, is cut before anything beside it goes, and keeps four letters or more, on a line of its own
  over the change where one line has no room for both; only the least cards, under 50 wide or one low line under 80, are the figure alone; in a small card the company or the price held stands beside it
  only once it is whole. (Tests `S21123_`, `S21120_`.)
- **[S-21124]** **The dashed line's words** stand where nothing else is, at its end or its start, over or under it; with no free place
  they are the first named fact where the card has a row more for it, else they are left out.
- **[S-21125]** **No part comes or goes with a digit.** What a card has room for is measured at the widest each live text can become:
  every worth and price under 100,000 as "88,888.88" (rounded "88,888"), a longer one and a rate at its own count of digits, a percentage as
  "−88.88%" (a rate's "−8.88%"), the money moved as a tenth of the headline, the day as the language's longest
  weekday, a time as the widest on the user's clock (`HeldTime`). A rarer, wider value counts as itself. (Tests `S21125_`.)
- **[S-21127]** **A rate names both its currencies wherever it says its figure beside a word** ("1 CHF", "1.0739 EUR"), and a currency's code is never
  cut. A line too short for the caption's type says both with the words at 9 and the figure as large, or on two lines where it has the height, else by the codes with everything at 9 ("CHF/EUR 1.074"); a card with room for none of
  them is the figure alone, as the least card is. (Test `S21127_`.)
- **[S-21128]** **On no card a coloured change lies on a plate** of its colour's own ground (`ColourRole.GainGround`, [S-21126], `CriticalGround`), 4 wider at
  each side: green or red is never on a bare wallpaper. It is there in every state, an old answer's change lies on it dimmed. The room for it is kept whatever the change's colour is. A named gain is primary there, its
  sign says which. (Test `S21128_`.)
- **[S-21129]** **Without shares the company stands in the body** at every size that has it, with the title bar over it too: cut before it is left out or a new card's
  headline gets smaller for it, and never given up for the bar's state. (Tests `S21129_`.)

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
  after-hours print against the regular close stands at the title bar's end ([S-20093]: "After hours 412.10"; its time and its
  change on the hover): pre-market
  before the bell, after hours after it, the latest of the two while closed; the state is then not said again. Timestamps are kept paired with closes (nulls drop both halves; out-of-order series are sorted).
- **[S-1310]** The colours are roles, not settings (family decision 2026-10-29, [S-6706]): the change's text and the graph are Gain up
  and Critical down ([S-21103], [S-20690]; until 2026-12-23 a rise was secondary in the text); every other text is primary,
  secondary or tertiary.
- **[S-1311]** What it is the price of: a listed symbol by its ticker ("MSFT"), a coin by its name from the search pick ([S-12481]).
  **Market hours** ([S-11800], on by default, not for a coin) shows the state ([S-21102]), told every minute on the shared ticker
  (render only). **Refresh** in the card menu, with the quote's age. No quote: "--" and why ([S-12813], [S-21106]): "“X” is not a
  symbol" for a refused symbol, "No quote for that symbol" for an empty answer, else the fetch's own sentence (the SDK's
  `StockQuoteLines.Caption`), nothing while not set up (the card's Set up covers it); a service that failed with nothing held is the
  message with Retry ([S-18673]).
- **[S-2770]** A small card is concise ([S-666], user decision): the headline, its change and the history. A larger one adds what the
  same answer already holds ([S-21121], [S-21122]; 2026-12-23): the highest and lowest, what the change counts from, the hours, the
  last trade. No volume, no ratios, no range chips: the period is the **Timeframe** line ([S-2778]).
- **[S-11160]** *(Retired by [S-17700]: the price is one subject of the Stocks widget, its chart its graph.)*
- **[S-11161]** *(Retired by [S-17701], now by [S-20090]: a stock is one item.)*
- **[S-2778]** Its options are all on the properties menu ([S-3719]); it has no settings page: after **Shows** ([S-17700])
  what it quotes: **Symbol** (the search of [S-1307]; the line Set up opens: until a symbol is chosen the card's Set up row
  says "Choose a symbol", [S-1862]) and **Shares owned** ([S-2776]) with **Buy price** under it ([S-21111]); after a divider the time it covers: **Timeframe** (a slider with its steps, root [S-20392]: 1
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
  and logged; 0 to none silently. The worth is amount × price in the quote's currency, never
  converted, to the cent (`StockHolding.Worth`); the quote is in the whole currency whatever its venue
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
  naming it) and **Currency** (the default first, naming it), each a search ([S-3722]) over the published codes that start
  with what is typed, the one that holds with the dot; then the source's credit as a note. (Tests `StockRateMenuTests`.)

Needs a live pass: the widget against the real services (a listed symbol through a session and its extended hours, a
coin, an ECB publication day and a weekend), the symbol search, the pointer's moments over a graph, offline with a
restored shelf, and the Windows region read (`GetUserDefaultGeoName`) in the packaged build.
