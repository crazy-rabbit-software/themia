# Rss

The module `rss` ([S-6911]): headlines from one or several feeds, merged newest first; the first
widget built on the kit (root `SPEC.md`, The widget kit (KIT), [S-7000]..[S-7063]). Its tags are this
file's alone; the root `SPEC.md` holds what it reads of the host, with their root tags: the saved
feeds ([S-1300]), the network guard ([S-1301]), the site icons ([S-1304], `IWidgetHost.Favicons`,
the SDK's `SiteIcons`), the feed sync ([S-2661], `IWidgetHost.Feeds`) and the parser (the SDK's
`FeedParser`).

Owning files: everything in this folder: `RssModule.cs` (descriptor, view factory, JSON context),
`RssConfig.cs` (the feeds, the fields; an `IKitConfig`), `RssSpec.cs` (the kit spec, a feed
entry as a kit item, a headline's actions), `FeedAggregate.cs` (the merge, the outcomes,
the title), `RssView.cs` (a kit view over its `FeedSource` on `IWidgetHost.Feeds`, and its status's
stale rule), `RssMenu.cs` (its properties-menu lines, from `KitMenuLines`), `Preview/` (Debug renders: `--state
sample|single|stale|failed|empty|loading`, sample feeds on the reserved `.example` domain),
`Localization/Locales/` (its own `RssStr`, 30 languages). Tests: `Tests/RssTests.cs` and `Tests/RssMenuTests.cs` (run by
`tests/Themia.Modules.Tests`); its configured state is the module host's `RssStateFixtureTests`.

- **[S-1302]** Rss reads several feeds (`RssConfig.Feeds`, up to 12, the menu's list ([S-7510]), each
  address checked as it is typed), fetched in parallel through the shared cache and merged
  (`FeedAggregate.Merge`, classic S-30): newest first, undated last in arrival order, none cut
  ([S-20014]). Repeated and blank addresses fold; refused ones are not fetched. A
  feed that fails while others answer is a partial refresh: the status's problem glyph ([S-12481]), one tooltip
  line per failed feed ("Tech Daily: Couldn't connect · updated 10:42", [S-7042]; classic S-34/S-35); all failing shows every reason; every feed answering with
  no items is "This feed has no articles" once, not that reason per feed ([S-7040]). Its title and its ages: [S-22097], [S-22095].
  `FeedUrl` is gone (no compatibility).
- **[S-1303]** Rss **Refresh** (card menu and item menu, classic S-15): the network now, past the
  cache's freshness and the back-off, through the feed sync ([S-2661]). While a fetch for one of its
  feeds is out, the kit status's ring turns ([S-12481]) (classic S-33), so Refresh is never a button with no
  visible effect; the card menu's line says how old the oldest list on screen is ("Refresh · updated
  4 min ago", [S-7042]; the age is never drawn on the widget).
- **[S-20012]** **One layout with every list, and no Rows** (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the
  other list widgets as well."; WR-124: "the amount visible is always just dictated by the size of the container/widget."): an
  `IListLayout` of one kind, its rows, so its Layout tab has no "List type" (root [S-19926]) but **Density** and its Details
  card (`ListLayoutLines`, `PartLines`). It stores no rows (`IKitRows`, root [S-19929]): a new card stands four headlines and
  its size decides how many are seen; the last it reaches is cut by its foot and the rest scroll in. Tests
  `RssTests.S20012_`, `RssMenuTests`.
- **[S-20014]** **No Articles setting: the list holds all its feeds hold** (owner, 2026-12-22: "could we also remove the article
  setting and then do infinite scroll by fetching more? if not reliably possible keep the articles."): every entry of every
  feed's document, merged, a scroll away. Older articles are not fetched, as the format has no reliable paging: a feed is one
  document, and the next-page link of RFC 5005 is an extension few feeds carry. A bound stays in code, `FeedParser.MaxEntries`,
  100 a feed (parsed and saved alike), for a site that serves its whole archive. A feed is asked for and cached by its address
  alone, so every widget on it shares one answer. A stored `maxItems` is an unknown key and is ignored. Tests
  `RssTests.S20014_`, `RssMenuTests`, `FeedParserTests.S20014_`.
- **[S-11403]** **Its rows** ([S-2440]): headlines in its **Density** ([S-17330], the shared line; it took the Lines per headline's
  place), one **column** at every width ([S-17943], WR-18), a new one 300 x 270, its head's 30 with it ([S-20012], root [S-20303]). Each headline
  keeps its one size and a resize stores none ([S-14500], [S-14502], [S-14810]). Tests `RssTests.S11403_`, `RssMenuTests`.
- **[S-22095]** **What a headline says** (`RssSpec.Lines`, on the list item of root [S-21592]). Regular, 60, a new widget's: a headline that needs two
  lines takes them, one that needs one has its summary under it; the last line the feed and the age. Dense, 40: the headline over the feed and
  the age. Compact, 30: the headline and the age. Nothing leads it: a column of site icons said nothing the feed's name does not. The age is the
  lists' short one ("4m", "3h", "2d", from a week the date). A stored density and stored parts stay. Tests `RssTests.S22095_`.
- **[S-22096]** **Its feed** is the one it came from by that feed's own name, else its host (`FeedAggregate.Name`), not the site its link leads to: a feed
  of links to many sites is still one feed. Test `RssTests.S22096_`.
- **[S-22097]** **Its title bar** says "News" until the user names it (it was every feed's name in a row, which no bar holds), and "5 today", how
  many headlines are of today; nothing with none (root [S-21603]). Tests `RssTests.S22097_`.
- **[S-22098]** **Its small forms** (root [S-22110], `RssSpec.Face`) say "5 today" ("0 today" too), the newest headline with its age and, from Dense, its feed, and the ones
  after it. Test `RssTests.S22098_`.
- **[S-1305]** *(Retired by [S-11403]: the lines, the columns and the fields are the config's.)* Rss ladder (the kit's rich look, `KitLadder.Plan` over `RssSpec.Spec` ([S-7031]) on the
  family's rows, [S-6711]): one row per headline, its title the name (one line, ending in an
  ellipsis), its age the value, the site's name on the second line and the summary on the third,
  the site's icon as the lead; the lines grow with the tile both ways, the rows that fit whole show
  and the rest is a scroll away with the shared fade ([S-1281]). By tier: XS and S the headline
  (S with its icon and age); Wide one line per headline with icon and age; M and Tall two lines
  (the site's name); L three (the summary); XL three in two columns, read left to right. With no
  feed the card's Set up row says "Add a feed" ([S-1862]).
- **[S-1306]** No reading pane at any size (retired: it read one item beside the list; user
  decision, the feed is its headlines). A click on a row focuses it; a double-click opens it
  everywhere, as every list on this desktop, through the host's launcher ([S-7062]; fixed: the
  widget started the browser itself). Item menu (`ItemMenu`, from `KitMenu`): Open (Enter), Copy link (Ctrl+C); Refresh is the bar's (root [S-23693]). Keys through the shell's
  keyboard lease (`IWidgetKeys`, [S-800]; a click in the widget takes it): the kit's one key map
  ([S-7020]): Up/Down/Left/Right step, Page Up/Down, Home/End, Enter opens, Ctrl+C copies the link, the Menu key opens
  the menu, Escape lets go; with nothing focused every movement key but End lands on the newest
  headline (it was the last one for Up and Left, `ItemCursor`'s answer; now the one every list
  gives).

- **[S-20398]** **An address is typed in its row** (WR-128; the box of root [S-20126]): a feed's own, and under the feeds an
  empty one that adds what it is given. An address already in the list is not added again: a box keeps what it holds on Enter
  and once more as it is left. Test `RssMenuTests.S20398_`.
- **[S-7510]** Its options are on the properties menu ([S-3719], user request 2026-10-19; the
  settings page is gone). The Content tab: **Feeds**, the menu's editable list ([S-3729]): a
  feed's line is its address without the scheme, dragged to reorder ([S-3732]), its submenu its Address and
  Remove; the box Add a feed under them takes another's ([S-20398]); both are checked by `WebInput` as they are typed (the trust
  boundary: refused with the reason, never repaired, trimmed when given), and Add a feed is greyed at 12, saying the list is full.
  Its parts `source`, `preview` and `date` stand in the Layout tab's Details card under its Density ([S-19003], [S-20012]: Show
  source, Show preview, Show date; `RssConfig.Shows`, the kit's fields, follows from them). Nothing
  else stands under the feeds ([S-20014]). How often the
  feeds are asked is their Refresh line, one value for every news feed widget (root [S-20660]).

Needs a manual pass: real feeds (RSS and Atom, one on the local network, one failing beside two that
answer), Refresh with the spinner while it is out, a headline opening in the browser by double-click
and by Enter, Copy link, the site icons of real sites, a restart with the feeds restored.
