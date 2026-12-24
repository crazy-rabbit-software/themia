# Contacts

The module `contacts` ([S-6911]): the people of the signed-in accounts, as a list, a compact list, a
details table or cards, searched and opened. Its tags are this file's alone; the root `SPEC.md`
holds what it shares, with their root tags: where the people come from and the config ([S-580]), the
layouts ([S-581], `ContactRules.Effective`, `ContactsPlan`), the details columns ([S-582]), that every person is listed ([S-583]), the
search ([S-585]; the head's, [S-18830]), the avatars ([S-586]), the person's menu ([S-587]), the shared
source ([S-588]), the ladder and the keys ([S-1270], [S-1271], [S-1273], [S-1275], [S-1277],
`ContactRules`, in the SDK).

Owning files: everything in this folder: `ContactsModule.cs` (descriptor, view factory, JSON
context), `ContactsConfig.cs` (with its Set up sentence), `ContactsPlan.cs` (each layout's plan and sizes on the family's
rows and cells), `ContactsView.cs` (the layouts drawn from the family's blocks, the head, the
selection and the keys, the person's menu, over `IWidgetHost.Office`), `ContactsMenu.cs` (its
properties-menu lines: the SDK's account lines and every list's layout lines), `Preview/` (Debug
renders: `--state sample`, a fixed address book on the reserved `.example` domain),
`Localization/Locales/` (its own `ContactsStr`, 30 languages). Tests: the shared rules' are Core's
(`ContactsAndBirthdaysTests`, `ContactsFitTests`); the ladder's `Tests/ContactsPlanTests.cs`; the
config's are the module host's (`ContactsHostTests`, `OfficeConfigTests`); the menu's are
`Tests/ContactsMenuTests.cs`.

- **[S-16972]** **Contacts on the item base** (owner, 2026-11-23: "same should be done for email and contacts too, although
  contacts has the search box that should be kept"; 2026-12-23: "there is just not enough information density in them. also the
  paddings on the sides are not equal everywhere"): a person is an item (`ContactItems.Item`, its lines the scheme's, root [S-21592]): the
  number at the right of the name in every size, **Compact** their company behind the name from 380 wide; **Dense** the address under the name, from 420
  wide at the right of "job · company"; **Regular** job and
  company, then the address on a line of its own. A line says one kind of fact for everybody, by the card's width alone (`ContactItems.Common`): what a person
  lacks leaves its place empty. While the list's widest number leaves less than 96 for a name (under 270 or so, root [S-21596]) there is no picture and the number stands under the name (the addresses
  where nobody listed has a number), in Regular the company between them. Their initials are 32 (absent in Compact), every text and
  every number 12 from its edge. A cell says the company, else the job; the large one job, company and number. A number to call and an address are never cut: where
  one does not fit whole it is not said. A wide card has a second column from where each still says all of it: Regular from 600, Compact from
  760, Dense from 840 (`ContactItems.ColumnLeast`, root [S-21600]). A card too small for the list (root [S-22110]) says the first person by what a list
  as wide says of them, then the names after them as large as the first, the same in every type and item size; never a count (`ContactItems.Face`). A **Table** has the columns
  Name, Phone, Company, Email, Role, given room in that order ([S-21606]), no initials. Every part shows on a new list; the user leaves out Role
  (company and job), Email or Phone. The kinds of list [S-19910] names, its
  items under the head ([S-18830]) (`ContactsModule.Sizing`: the base's sizing and the head's band of 30). Every person is
  listed and the card decides how many are seen, a new one five; the last is cut by its foot and the rest scroll in (root
  [S-19929], WR-124: the Rows and People settings are gone). A click writes to them, else calls them ([S-1277]); the keys are the item base's
  ([S-16955]) and type-ahead puts the cursor on a name ([S-1983]); their menu is [S-587]'s. Its page: Accounts;
  on the Layout tab the lines of [S-19914]. Its old Layout and Columns, Lines and Grid rows are gone with `ContactsLayout` and `ContactColumn`; a stored
  one is dropped at load. Tests `ContactItemsTests`, `ContactsMenuTests`.
- **[S-19910]** **The kind of list first** (owner, 2026-12-22, WR-117: "for the list items first you should select what kind
  of list: e.g. List, Grid, Table, Vertical List, and then you should be able to select the item style"; "implement this
  for the contacts only first. so that i can take a look and see how it is."; "i meant horizontal list."): **List type**
  (root [S-19926]) offers **List** (a new one), **Horizontal list**, **Grid** and **Table**; Dense list and Compact list are
  no styles any more (a stored one is repaired to List, [S-6004]). `ContactsConfig` is the reference of every item list's
  layout (`IItemListLayout`, root [S-19925]). Tests `ContactsMenuTests.S19910_`.
- **[S-19911]** **A List's density** (WR-114): `ContactsConfig.Density`, its own setting, Dense on a new list (40 tall, the
  monogram 32), Regular 60, Compact 30 on one line; the item base draws the density's arrangement
  (`IItemList.Arrangement`: `ItemDensities.Style`). Offered for a List alone (`IListDensity.OffersDensity`); a value that is
  no density is repaired to Dense. Tests `ContactsMenuTests.S19911_`.
- **[S-19912]** **A Grid's and a Horizontal list's item style** (WR-117: "the item style, like Icon only"): `ContactsConfig.IconLayout`, the
  desktop's icon layouts: the monogram with the name below it (a new grid), the name beside it, or the monogram alone (the
  name in its tooltip). The people stand in the desktop's icon cells (`ListLayouts.Cells`, root [S-19900]); a value that
  is none of the three is repaired to the first. Renders `--style grid --config {"iconLayout":"beside"}`, `"iconOnly"`.
  Tests `ContactsMenuTests.S19912_S19913_`.
- **[S-19913]** **Their item size** (WR-119; WR-116: "the same size as the desktop icons (including the size selector that the
  ones on the desktop have as well)"): `ContactsConfig.IconSize`, Small (32), Medium (48, a new grid) or Large (96), the
  widget's own and not the desktop's one size; the cell is the desktop's at that size, so the card's least and natural
  follow it (Medium, name below: 160 × 130 least, 240 × 230 natural). A value that is no size is repaired to Medium. Renders
  `--style grid --config {"iconSize":"small"}`, `"large"`. Tests `ContactsMenuTests.S19912_S19913_`.
- **[S-19914]** **The Layout tab** (WR-114, WR-117, WR-122; every list's lines, `ListLayoutLines.Add`, root [S-19927]): under
  List type a List's **Density** and **Each item shows** (its parts, [S-16950]); a Horizontal list's and a Grid's **Item
  style** and **Item size** (root [S-19902], [S-19901]); a Table's **Columns** (its parts under the table's word) and
  **Column titles**. Nothing of another kind is offered. The other tab keeps Accounts. Renders `select-<theme>-style-contacts-list`, `-horizontal`, `-grid`, `-table`. Tests
  `ContactsMenuTests.S19914_`.
- **[S-19915]** **The head of a Transparent list** (WR-118): where the people stand apart as cards of their own (Transparent, a
  List, a Horizontal list or a Grid) the head runs edge to edge, by the shared rule (root [S-19904], [S-20061]). Render
  `--background transparent`.
- **[S-19014]** *(Retired by [S-18830]: the search box detail is gone; the head's search icon is the one search.)*
- **[S-16973]** **Contact** (`contact`, owner: "contact should get a single too"): one person the user picks (**Person**: one of
  the people the contacts widgets read last, `ContactsSeen`); no one picked is the Set up message ([S-20521]); the one picked in no
  address book any more, every one of them having answered, is the same message in its own words: "This person is no longer in your contacts" and
  Set up, which opens its page at Person (`ContactFacts.Gone`; one that did not answer is said instead). While nothing is read yet the card is "--"
  and why (WR-10). A click writes to them, else calls them, a right-click their menu; the card lights as the
  person ([S-11940]). Its page: the accounts, Person. Tests `ContactFaceTests.S16973_`, `ContactsMenuTests.S16973_`.
- **[S-21663]** **Its buttons** (`ContactWay`): call, then write, always in this order, 22 x 22 with a mark of 16; one whose number or address is not
  there, or cannot be opened, is not drawn. A press opens the phone link or a new mail through the host's launcher
  (`OpenContactLink`), never while the desktop is arranged. Tests `ContactFaceTests.S21663_`.
- **[S-21664]** **One design; the box picks its form** (owner, 2026-12-23, WR-171; `ContactFace`, pure; natural 300 x 60, no title bar: the person is the
  title). The picture is their initials on a round ground of 32 at every size. The Style choice (Row, Thin row, Tile) and the parts are gone: a stored
  `base`, `hiddenParts` or `partOrder` is dropped on load and said in the log ([S-1050]). Tests `ContactFaceTests.S21664_` walk every box from
  20 to 800 on both axes: all whole, nothing over another, a larger card never says less. Render `--state named`: someone of whom only the name is known.
- **[S-21665]** **The small forms**: under 54 high the longest of name, first name, initials that is whole, the initials with 4 at each side down to type 9, else the person glyph of 12, alike at every widget scale; from 200 wide the
  name, from 240 the number, from 300 the buttons; under 110 wide the picture over the name, else the first name; under 100 high name, job and number,
  from 180 wide the picture before them, from 240 the company and the buttons at the end; from 110 x 100 name, job and, from 120 wide, the number over two
  equal buttons; from 200 x 100 picture, name, job and a line with the number and the buttons. What stands beside the name goes by the card's
  width alone, so a long name is cut and moves nothing. A number is whole or not there: the buttons and the picture give way to it. What could not be read again is
  an amber mark after the name in every box from 60 wide, the words giving way to it; under 60 the name is dimmed. Tests `ContactFaceTests.S21665_`.
- **[S-21666]** **The card from 280 x 130**: the picture, the name (20; 14 where it is not whole) over job and company (the company leaves whole), then
  rows of 30, label, value and its button: every number, every address, the account while several are connected, the next meeting and the last mail
  ([S-21667], fuller where there is room). A row that does not stand whole over the inset at the foot is not drawn; the first number and address come first, then the meeting and the mail, when and where the meeting is, the company where
  the head has no room for it, the account and the other numbers and addresses, last the mail's first words.
  From 700 wide, where each half has the room of what it says, meeting and mail take the right half. Under 280 wide from 200 high the same as blocks, a label over its value, under two
  buttons in words (one under the other where both words are not whole side by side), the company under the meeting and the mail; a number or an address too long for one line there is whole on two.
- **[S-21667]** **What the desktop holds about them** (`ContactAbout`, pure): the next meeting they organize within seven days, not over, not declined, not
  all day; the newest mail from them. Both are joined by any of the person's addresses, case aside, from what the calendar and mail widgets
  have loaded (root [S-21662]) and looked at again each minute; nothing is asked for, so without those widgets, or without a match, the
  rows are not there. The meeting is its name, on one line with how long until it at the end, on two over "in 18m · 11:00 AM · Room 4.12" in the
  schedule's words (`ScheduleWords`), the place on a third line where both are not whole on one, its first part ("Room 4.12") on
  the second while there is no third. The mail's age stands at the end of its line, on a narrow card of its label's. Tests `ContactFaceTests.S21667_`.
- **[S-20521]** **A Contact with no one picked is not set up** (WR-44: "when there is an error or the widget is not properly setup
  it should not show the individual items anymore"; WR-47: single items too): the card's Set up message (root [S-1862]) stands
  in place of the face, "Choose a person" and Set up, which opens its page at Person; while no account brings people there is
  no Person line and it opens Accounts. A picked person without a contacts account is the same message in the account's words.
  The Contacts list keeps saying it under its head ([S-15785]). Before, the face stood there with "--" and "No one picked".
  Render `--state nobody`. Tests `ContactsMenuTests.S20521_`.
- **[S-20385]** **Person** is a lookup by name among those people (`WidgetMenuLines.Search`), "Pick a person" first, never a list of 200;
  someone no longer there is said so. Tests `ContactsMenuTests.S20385_`.
- **[S-11406]** *(Retired by [S-16972]: each layout's sizes are the item base's arrangements'.)*
- **[S-584]** The head's search asks for the keyboard while it has the keys ([S-18830], root [S-18803]; Escape closes it). It
  starts empty: the `defaultSearch` setting is gone ([S-3796]).
- **[S-1272]** *(Retired by [S-16972]: the item base lays the people.)*
- **[S-1276]** *(Retired 2026-12-22 by [S-583], WR-124: every person is listed, there is no People count.)*
- **[S-7511]** Its options are on the properties menu ([S-3719], user request 2026-10-19; the
  settings page is gone): first **Accounts** (the block every account widget has,
  root [S-20030]; the Contact's first too), and the Layout tab ([S-19914]). Its Layout, Columns, Rows and
  People lines are gone ([S-16972], [S-583]).
- **[S-2045]** **A click on the card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Root [S-2005]):
  neither the Contacts nor the Contact view is an `IWidgetOpens`. A person's own click writes to them, else calls them
  ([S-1277]); a click on the head, on the room under the last person or on the Contact whose person is gone does
  nothing, and that card lights under the pointer only while it shows a person (WR-92). Before, such a click opened the
  account's contacts on the web. Tests `ContactsOpenTests.S2045_`.

Needs a live pass: a Microsoft, Google and CardDAV address book with a few hundred people (search,
the menu's email, call and message hand-offs), and the head's search under the keyboard lease.
- View links: a row or cell is its person (address, else name); the pointer or the keys' selection on it
  publishes them, and their row takes the hover fill while they are pointed at elsewhere on the view (another contacts
  widget, the next meeting's organiser line); a mail or a meeting of theirs never lights it ([S-11940], [S-11965]).
- **[S-12450]** *(Retired by [S-16972]: the item base lays the people.)*
- **[S-14817]** *(Retired by [S-16972]: the item base lays the people.)*
- **[S-15775]** *(Retired by [S-18830]: the head stands on the card's top edge, the people right under it.)*
- **[S-15776]** **The empty, no-account and offline faces are rendered** (WR-10): `none` (an account with no people: "No
  contacts" inside the first of the "--" rows, root [S-16959]), `noAccount` (its own setup sentence and Accounts inside the
  first row) and `offline` (the account's "No network" inside the first row, the other rows "--"); `loading` (nothing read yet), `noHit` (a search nobody
  answers) and `longName` (a long name, company and address) too.
- **[S-15785]** **The face stays in every state, its rows one size** (WR-6, WR-10, WR-11): the head ([S-18830]) stands in
  every state (loading, no account, a problem, nobody); the state's "--" rows, the first saying why, stand under it at the rows'
  one size (`KitStatePanel.RowPitch`). With no account contacts sets up in place, as the calendar does
  (`ISetupRule.SetsUpInPlace`): its own line "Add an account to show your contacts" (its setup sentence) with the way to
  Accounts over the empty rows, never the rows alone. Tests `ContactsPlanTests.S11406_S15785_`, `WidgetLivenessTests`.
- **[S-15797]** *(Retired by [S-16972]: the item base lays the people.)*
- **[S-17942]** *(Retired by [S-18830]: no field opens from the card menu: the head's search is held open by the render states `search`, `searching`.)*
- **[S-18783]** *(Retired by [S-18830]: the field is gone; the head is the fence's title bar (root [S-18800]).)*
- **[S-18784]** *(Retired by [S-18830]: the field opened from the card menu is gone; the head's search stands in its title's place, moving nothing (root [S-18803]).)*
- **[S-18785]** *(Retired by [S-18830]: the field is gone with its frame.)*
- **[S-18830]** **The contacts' head** (owner, 2026-12-17, WR-108: "the contacts should have the same design as the fences,
  they should have a header as the fences do, then there should be the search icon on the right which turns the header into
  the search input"): the head base on the card's top edge (root [S-18800], `HeadView`), the people right under it, its band
  counted in the least, natural and most (`ContactsModule.Sizing`, root [S-18801]). Its title is the list's own
  (`ContactsConfig.Title`, renamed in place by a double-click on it or the card menu's Rename, root [S-18802]), else
  "Contacts", the kind's word; the kit's status stands in it before the search icon. The icon turns it into the search
  (root [S-18803]): the people filter as typed by what the box searched before ([S-585], `ContactRules.Visible`: name,
  address, company, number), Enter or Down puts the cursor on the first found, nobody found says "No contacts found." in the
  state row. It is the one search: the **Search box** detail, the field over the people, the card menu's Search and their
  strings are gone. Renders `--state search`, `searching`, `searchClosed`, `title`. Tests `ContactItemsTests.S16972_S18830_`,
  `ContactItemsTests.S18830_`, `ContactsMenuTests.S16972_S18830_`.
