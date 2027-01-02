# Changelog

What changed in Themia for the people who use it, newest first. The changelog on
themia.app and the Store's "What's new in this version" are taken from it.

Every version has a line `## [1.2.3] - 2026-12-31`, if you like one sentence under it, then its notes
under Added, Changed, Fixed or Removed. A note is plain text (no bold, code or links) in the words the
app uses. What is not released yet stands under Unreleased; a release moves it under its number.

## [Unreleased]

### Added

- Show the desktop over your windows: press Win+Shift+W to see your widgets, fences and icons above everything that is open, and again to go back. Esc or a click beside them goes back too, and holding the key shows them only until you let go. Your windows stay where they are. Settings, General has other keys for it, or switches it off.
- Backups: Themia saves your views, widgets and settings by itself once a day, and before an import, a reset or an update changes them. Settings, General lists them under Data: restore one with a click, or back up now.
- Fences: more rules to sort by. Under More rules a fence sorts by name, by what a shortcut points to, by size or by date; any rule is enough or all have to match, and each can be reversed.
- Fences: see on a fence's page how many icons match, sort what is on the desktop already with Sort the desktop now, and choose which fence comes first if several match.
- Fences: show one fence on every view. Right-click it and choose Show on every view, or switch it on on its page. Its place, its look and its icons are then the same everywhere, and what you change on one view changes on all.
- Fences: several in one frame, as tabs. In edit mode drag a fence onto another's title bar, or select several and choose Combine as tabs. Click a tab, turn the mouse wheel over the tabs or press Ctrl+Tab to switch. Each tab keeps its own icons, rules and sorting, and can have its own colour.
- Fences: drag an icon or a file onto a tab to put it in that one, or hold it there a moment to open it. Right-click a tab to rename, move, separate or remove it; in edit mode, drag it out to make it a fence of its own again.
- Move to view: right-click one or more desktop icons and send them to another view.
- Find icon: press Ctrl+F on the desktop, or right-click it, to search the icons of all your views. Choosing one takes you to it. Just typing a name works too.
- Double-click the empty desktop to hide everything on that display, and again to bring it back. Settings, General can make it hide only the icons and fences, open a program, file or folder of your choice, or do nothing.
- Open items with a single click: Settings, General follows what Windows is set to, or you choose one click or two. It holds for desktop icons, fences and file lists.
- A folder on the desktop can show its contents: right-click it and choose Show as widget.
- Copy style: give one widget's look to others. In edit mode, right-click a widget and choose Copy style, or press Ctrl+Shift+C, then click the widgets that should look like it. Esc stops.
- Clock: give it a name, like Mum or Office New York. It stands in the city's place, and under a clock on your own time. Point at it to see the city.
- Icon tint: show all your desktop icons in one colour. Settings, Appearance, More has it under Icons, with its strength. A fence or a file list can have its own, or none, under its Appearance. Photos keep their colours.
- Fade widgets you are not using: after some seconds without the pointer, widgets and fences fade towards the wallpaper, and come back at once when you go near them. Settings, Appearance, More, When not used. You choose how soon and how much, and each widget can stay out of it. One that warns or rings never fades.
- Title bars: give the title of a fence, or of any widget with a title bar, its own font and colour, and show its buttons only while you point at the widget. In edit mode, select the widget and open Appearance.
- Settings from Themia 1 bring the labels of your clocks with them.
- Align icons to grid: right-click the desktop and open View to have your icons stand in even rows and columns, as on the Windows desktop. Choose compact, normal or wide spacing. Each view has its own setting, and it is off until you turn it on.
- Weather summary: choose its alignment under Layout. With Right the icon is rightmost and the text stands left of it; with Centre all of it is in the middle.
- Switch views without the view bar: on the desktop, press Alt+Left or Alt+Right for the view before or after, or Ctrl+1 to Ctrl+9 for one by its number. Alt and the mouse wheel over the empty desktop, a sideways swipe with two fingers on a touchpad or a touch screen, or a wheel that tilts do it too.
- Drag an icon or widget to another view: hold it at the left or right edge of the display for a moment and the next view comes. Let go to put it there; Esc takes you back.
- The view bar's tooltips and menus show the key of each view.

### Changed

- A desktop icon is now in one view instead of all of them. Drag it to another display to move it; a fence takes its icons along. New files appear in the view open on your main display. When you update, every icon stays in its fence, or goes to the view on your main display, and your layout from before is saved.
- Selecting with the mouse is quicker: the rectangle and the icons it touches follow the pointer at once, also on a desktop full of icons.
- Weather summary shows the weather now and nothing else: a large icon, the temperature, the sky in words and your place, with what it feels like, the wind and the humidity where there is room. Its graph and its title bar are gone.
- System widgets: the title bar shows only the values, with a comma between them. Point at one to see what it is.
- System widgets: a value in the title bar takes only the room it needs.
- A widget's Background, Card or Transparent, is now the first setting under Appearance. What only a card has, its colour and its background image, is listed while the widget has one.
- The edit bar and everything that opens from it have no outline any more: a soft shadow all round sets them apart from the desktop.
- Draw an area on the empty desktop and move the pointer away from its menu: menu and area fade out together.
- Fences that show matching desktop items: their items can't be dragged onto the empty desktop any more, where they only jumped back. The pointer says so while you drag, with the reason.
- Right-click menus: the top row has five commands at most, each with its name on one line, in every language. In edit mode Paste and Refresh of a widget moved into the list below. In a note's text, Strikethrough and Code did.
- Fences: an item you drag into another fence stays there, even if a fence with matching rules would take it.
- Create fence from selection is in edit mode's right-click menu too, when several desktop icons are selected.

### Removed

- Add widget here in the menu of an area you draw on the desktop. Create fence here stays.

### Fixed

- Create fence from selection: the fence stands where the icons were, shows all of them and covers nothing else. Icons far apart no longer make a fence over most of the screen. One icon alone no longer offers it.
- An icon on the desktop keeps its place when a program saves its file.
- A transparent widget no longer gets an orange or red background, and nothing in it moves, when its value gets high: only the value and its graph change colour.
- Right-click menus: a long line is no longer cut off, in any language.
- Themia no longer uses a little more memory with every right-click menu you open.
- Apps widget: the menu of an app from the Microsoft Store no longer offers Show more options, which Windows has none of for it.
- On a display smaller than the one a view was made on, an icon put beside a widget or a fence no longer ends up partly under it.
- View switcher: undoing a change to Show on every view no longer brings back its older settings.
- Themia could stay open in the background after you quit it. It now always closes.
- Edit mode: the corners of a widget are no longer drawn over a widget in front of it. A selected widget behind another shows them faintly there, so you can still resize it.

## [2.5.0] - 2027-01-01

All your apps in one widget, system widgets that show what you choose, and settings you reach with fewer clicks.

### Added

- System widgets: Refresh sets how often all of them read this PC, from every second to every minute.
- System widgets: Metrics adds more values under the graph, like the processor's temperature, clock speed or processes, video memory, or a battery's health.
- Disk: operations per second (IOPS), as metrics you can add.
- CPU: Show each processor draws a history for each one, not only its load now.
- Time span of system graphs: 30 seconds, 2, 3, 10 and 20 minutes too.
- The processor's temperature is also read from OpenHardwareMonitor, while its remote web server runs.
- Title bar text: set the words in any widget's title bar, first under Content.
- Image opacity: make a widget's background image as faint as you like.
- Fences that show only matching items say what they show at the top right, like “Images, Documents”.
- Apps: a widget with all your apps, those from the Store too. One click starts one, and Hide from list takes out those you don't want to see. The Apps widget of Themia 1 comes over with an import.
- System widgets: No graph, a layout style that shows only your metrics.
- System widgets: put the metrics in the order you like, and choose which of them the title bar shows.
- Colours: give each widget colours of its own, like its graph, download and upload, or the steps of the air quality. Under Appearance, with Default for each and Reset colours for all.
- System widgets: the reading itself, like utilization, memory in use, download or upload, is a metric too.

### Changed

- A battery's graph is amber from 50 % down and red from 20 % down.
- Every colour is picked from a few dots in its row, with a plus for all the others, like the accent colour. Icons too.
- The dots are the colours your widgets already use: first those set for the same thing, then the others.
- Background, Graph type and Title bar are buttons in their row, like Mode.
- A widget's background image is chosen, replaced and removed right in its row.
- Font is on the Appearance page itself.
- Restore purchases stands beside Upgrade, and is gone once Pro is on.
- Adding a Microsoft account is one click: Add is right in its row.
- A setting with two or three options shows them as buttons in its row, with nothing to open first.
- An account says when it last synced and how often it does, with Sync now beside it.
- An account is removed with a bin, called Remove; its counts of mails and events are only inside its card, where its nickname comes first.
- Import, Export and Reset are three buttons in one row, Settings, under Data.
- The edit bar and everything that opens from it have an outline in your accent colour.
- The edit bar and the view bar grow out of the edge of the screen instead of floating beside it.
- The settings and the widget gallery have a soft shadow all round, so they stand out from the desktop.
- The edit bar steps aside while you draw a selection on the desktop.

### Fixed

- A card has exactly the colour you pick, black in light mode too: its text turns light or dark to stay readable.
- A widget's background image has no settings while its card's colour covers it.
- Image opacity shows the right percentage below 50 %.
- Refresh takes effect at once in every system widget, also with several selected.
- CPU: with Show each processor on, every graph keeps its place and size, however idle its processor is.
- CPU: with Show each processor on, all bars are equally wide and equally spaced, on every screen scaling.
- In light mode, widgets and fences in Themia's own style are as bright as the edit bar and its menus.
- The widget gallery is light in light mode when Windows itself is dark, and its headings are readable on any wallpaper.
- Picking an icon or a font no longer rebuilds the whole list and scrolls it away.
- Clock and Date: the time and the date are no longer too large and cut off when Windows' own text size is above 100 %.
- Fences that show only matching items no longer make room for an item they don't take; let go there, it lands beside the fence. That holds for contacts, drives and other icons of Themia's own too.
- Lists in the settings can be put in order by dragging again, like metrics, drives and a table's columns; each row has a grip.
- Stock: gold, silver, platinum and palladium are found by their codes, like XAU/USD.

## [2.4.1] - 2026-12-31

Mostly fixes for what you reported.

### Added

- Folder and File search can sort by date created.

### Fixed

- With Thunderbird installed, opening a message from a mail server (IMAP) account shows it there.
- Taking a screenshot no longer hides the widgets when Themia pauses during full-screen apps.
- An update or removal that comes while Themia is just starting no longer waits half a minute for it to close.
- Removing the Notifications widget could close Themia.
- Gmail read through a mail server (IMAP): Open, and a click on a message, shows it in Gmail in your browser.
- After quick changes of resolution and scaling, widgets left at the wrong scale are drawn anew by themselves, without a restart of Themia.
- With a font of your own, words, dates and numbers are no longer cut off on widgets, such as weather, RSS, Tasks and Bluetooth devices.
- Tasks: when a widget shows a single list, its name no longer stands behind every task.
- The list of icons, such as for a widget's title bar, no longer stutters as it opens.
- A widget's Scale shows on the widget while you drag the slider.

## [2.4.0] - 2026-12-30

An easier start: a short introduction, your icons in a fence, and the weather where you are.

### Added

- A new Themia starts with a short note on how to use it, and with your desktop icons in a fence.
- Fences can take every new desktop item: All items, under New items in the fence's settings.

### Changed

- New weather widgets show the weather where you are, with nothing to set up. Windows may ask once whether Themia may use your location.
- The first view of a new Themia keeps a small margin to the edges of the screen, and its system graphs are cards.

## [2.3.0] - 2026-12-30

Your desktop icons on every view, and right-click menus that look like Windows' own.

### Added

- Show desktop icons: a switch for each display, in Display settings and when you right-click the desktop, under View. Off, that display shows none of them; on again, they stand where they stood.

### Changed

- Right-click menus have the name under each icon of the top row, as Windows' own do, and follow Windows' Context menu settings: commands as text in the list, Properties at the bottom, Show more options and Copy as path on or off.
- Your desktop icons are on every view now, each view with its own places for them. Icons you add yourself stay on the view you put them on.
- Deleting a desktop icon in edit mode deletes the file, as on the desktop itself: it goes to the Recycle Bin, and Ctrl+Z brings it back.
- A display that showed no desktop icons keeps showing none after the update, until you switch them on.

### Removed

- "Not on" your view in Add icon, Hide from this view, Remove from this view and Place new desktop icons: every view shows every desktop icon.

## [2.2.0] - 2026-12-29

Themia is here for Windows 10 too.

### Added

- Themia runs on Windows 10, version 2004 and later.

### Fixed

- Moving a desktop icon always shows the corners of the icons and widgets near it, also after it passed over a folder or went to another monitor.

## [2.1.1] - 2026-12-29

Desktop icons that always open, and clear help when buying Themia Pro.

### Changed

- About links to the changelog on themia.app, in place of a list of all versions.
- Desktop icons no longer count as widgets. They have their own gauge under Licence, and there is no limit, in the free version too.
- Buying Themia Pro now says what went wrong and what to do: the Microsoft Store is missing or turned off, no one is signed in, there is no connection, or the account can't buy.
- Licence says which Microsoft accounts can buy Themia Pro.
- Restore purchases says when the Microsoft Store couldn't be asked, or has no Themia Pro for your account.
- A desktop icon that can't be opened now tells you why.

### Fixed

- A double-click on a desktop icon opens it every time.
- Opening an icon on a sleeping disk or a network drive no longer freezes the desktop.
- Shortcuts of Steam games and web pages show their own icon again, not a blank page.
- The Recycle Bin's icon changes as soon as the bin is emptied or filled.
- Settings and menus are readable when Windows and Themia use different light and dark modes.
- Pause during full-screen apps shows at once that it is on or off.
- A monitor plugged into another port or a dock shows the view, scale and view bar it had.
- A monitor keeps its own view after a remote session or a virtual display used its number.
- A monitor slow to wake gets its own view back as soon as Windows knows it again.
- Delete no longer removes selected widgets of a monitor that was unplugged.
- A widget you hold while the resolution or the taskbar changes goes back to its place, instead of being drawn beside it.
- One monitor that fails, or reports no size while it starts, no longer holds up the others.

## [2.1.0] - 2026-12-29

Bring your settings over from Themia 1.

### Added

- Import settings takes the settings file of Themia 1 too. Your views and layouts, widgets and their settings, colours, shortcuts, to-do lists and drawings come over. Accounts need a new sign-in, and you are told first which widgets Themia 2 does not have.

## [2.0.2] - 2026-12-29

Updates that go in by themselves.

### Added

- About has a button to rate Themia in the Microsoft Store.

### Fixed

- Updates from the Microsoft Store go in while Themia runs. Themia waits until you are away from the PC, and comes back by itself with everything as it was.

## [2.0.1] - 2026-12-29

Themia Pro is on the moment you buy it.

### Changed

- Themia starts with Windows from the first install on. You can turn it off in Settings, General.
- Themia 2 keeps its files in folders of its own, apart from an older Themia on the same PC. Your settings move along by themselves.
- The note about your data is no longer in Settings.

### Fixed

- Themia Pro is on as soon as you buy it, with a thank you, and stays on. Before, a purchase could go through and Themia still held you to the free limits.
- The Upgrade button shows the price of Themia Pro.
- The name of the free version in Settings is in your language.
- Filipino: currencies, countries and other names that were still in English are translated.

## [2.0.0] - 2026-12-28

The big one: new layouts for almost every widget, desktop icons and fences, ready-made views, and less work for your PC.

### Added

- View switcher, a new widget: switch between your views from a card, in the same five styles as the view bar. It stays in its place on every view.
- Pick the task list right in the title bar of the Tasks widget, as in Notes: the arrow opens the lists of every account and of this PC, and makes a new one.
- The scratchpad can have several drawings: the arrow in its title bar picks one or makes a new one, each has a name, and two scratchpads can show the same one. What you have drawn is kept as a drawing of its own.
- Many notes, lists or drawings: the menu behind the arrow in the title bar has a search box.
- Scratchpad has a Clear everything button in its title bar and in its menu. Undo or Ctrl and Z brings the drawing back.
- The month calendar is drawn anew, in two layouts: Month shows calm numbers with a dot for each calendar, Wall calendar shows a grid with the names of your events. The month fills the whole widget, without a list beside or under it.
- The week calendar stands on a grid of days and hours, and all its days are equally wide.
- The search for a stock shows well-known ones to pick with one click before you type: NVIDIA, Apple, Microsoft, Nestlé, Bitcoin and more. The searches for currencies show the common pairs and currencies, your own first.
- Point at a day in one widget and every other widget shows it: calendars, forecast, screen time, habits, tasks, the next event and the date keep that day and dim the rest a little, on every display. Click a day and the other calendars and the screen time show that day.
- The same goes for an event, a task, an app, a person, a file, a drive and a device.
- A view can have a background image of its own, set in the view's settings. It shows on every display that shows the view, and your Windows wallpaper stays as it is.
- Each view has its own desktop icon size and layout. Set them with a right-click on the desktop under View, with Ctrl and the mouse wheel, or in the view's settings. Your views keep the look they have now.
- Appearance, Motion: one switch turns all animations off. Then nothing in Themia moves by itself.
- Where widgets are paused and you can see the desktop, a small line says so, for example while you present.
- The processor temperature is read from LibreHardwareMonitor too, beside Core Temp and HWiNFO: turn on Options, Remote web server, Run in that program.
- Every style has a light and a dark side. The widgets follow the mode of Windows with any style, unless you pick Light or Dark yourself.
- A colour you pick is for the mode you see. The other mode gets a matching one until you pick that too.
- Settings, General: Themia says what it does with your data. It never collects usage data and never sends any data to us.
- Add icon shows each type of icon in a column of its own, side by side.
- Add icon is one page: the desktop icons not on the view stand first, with their number, beside everything of this PC. Drop desktop icons anywhere on it to take them off the view.
- In Add widget and Add icon, a click takes a widget or an icon: it follows the pointer, and the next click places it. Escape gives it up. Dragging works as before.
- A click on the photo of the day opens its page on Bing. It is in the menu of the widget too.
- Stocks can be shown in another currency: pick one under Currency in the widget's settings. The price and the prices beside the graph are converted at today's rate.
- A note can go full screen, from its menu or the three dots in its title bar. Escape brings it back.
- Fences and every widget with a title bar can have an icon before the title: pick one under Title bar icon, on the Layout tab of the widget's settings.
- Copy and Cut in a widget's settings say so: the button shows a check with Copied or Cut for a moment.
- In edit mode, two lines go through the centre of the screen, to line widgets up by. The heavier grid lines are counted from them.
- Drives, network shares, Bluetooth devices, saved Wi-Fi networks and network connections as desktop icons, in the widget gallery with the other devices. They move, line up and go into fences as any desktop icon does.
- Add icon, beside Add widget at the top of the screen in edit mode: it shows the drives, Bluetooth devices, saved Wi-Fi networks and network adapters of this PC as desktop icons, ready to be dragged onto the desktop. What is on the view already has a check.
- Add icon is in the menu of the desktop too, right after Add widget.
- Add icon can show its icons with the text below, the text beside, or icons only. It is a preview: on the desktop they follow the layout set there.
- Add icon, beside Add widget at the top of the screen in edit mode: it shows the drives, Bluetooth devices, saved Wi-Fi networks and network adapters of this PC as desktop icons, ready to be dragged onto the desktop. The groups stand side by side, and what is on the view already has a check.
- The widget gallery can show every widget on a card or transparent. A widget added from it looks as it did there.
- The desktop icons of drives, devices and networks are live tiles: a drive or a battery fills its tile, a connection's traffic runs across it as a graph, and a large icon has the number in it. They work in every icon size and layout.
- Drives, network shares, Bluetooth devices, saved Wi-Fi networks and network connections as desktop icons. They move, line up and go into fences as any desktop icon does.
- CPU, memory, GPU, network, battery, temperatures and ping as desktop icons, each with its figure and, where it has one, its last minute as a graph. They are under System in Add icon, and the widgets of the same readings have Show as desktop icon in their menu.
- Quick settings such as Bluetooth, night light or the microphone, and shut down, restart, sleep, lock and sign out as desktop icons. A double-click switches or runs them; shutting down asks for a second one. Their page can set a single click instead.
- The Weather icon can follow your location: turn on Use my location in its settings, as in the weather, sun and moon widgets.
- Searching for a place, a stock or anything else in the settings shows that it is searching, and so do lists that take a moment to load.
- The weather of a place, a stock, a coin and an exchange rate as desktop icons: the sky with its temperature, and the price as a small graph. A double-click opens the page behind it.
- Today as a desktop icon, with your next event under it. A double-click opens the event, its menu has Join.
- The song that is playing as a desktop icon, with play, pause, next and previous in its menu. A double-click opens the player.
- A person from your contacts as a desktop icon, with their photo or their initials. A double-click writes them an email, the menu can call them too. Pick Contact in Add icon, or Show as desktop icon in the menu of a contact.
- Your unread emails as a desktop icon. A double-click opens the inbox.
- Holding Enter or Space on a quick setting switches it once, not again and again.
- Opening a Wi-Fi network's icon connects to it; its menu has Connect and Disconnect.
- The date widget has nineteen new styles, among them a desk calendar, a tear-off block, a flip board, wheels, a watch window, a stamp, the week as pills, a small month and rings for the year.
- System widgets come in three styles: a bar chart, a gauge that follows the card's edges, and a progress bar, with coloured sections for high values.
- Air quality can be a gauge as well as a bar. On both a point shows where the air stands, and the level it is in lights up.
- The CPU widget can show each processor.
- Themia Free now includes 3 views, and Settings shows how many views and widgets you use.
- With Themia Pro, the Licence tab in Settings thanks you with confetti and shows your views and widgets as unlimited.
- The mail, calendar and contacts servers under Add an account show the logos of the services they are for.
- Exporting settings says what the file holds. Everything that asks "are you sure?" now asks in a Windows dialog.
- Add a view shows each view on your own screen before you add it: seven ready-made ones, Focus, My day, This PC, Weather, Music, News and stocks, and Files, and an empty one. Pick one at the bottom of the screen, then press Add.
- The ready-made views are small and tidy: every widget has the size it reads best at, with the same gap between all of them and your wallpaper free around them. A larger screen shows more wallpaper, not larger widgets.
- A new view has all your desktop icons on it once you add it, clear of its widgets. The preview shows the widgets alone.
- Each view has a switch for placing new desktop icons on it. A view's icons are the ones you placed there.
- Reordering views and lists shows the new order while you drag.
- In Settings, what a card opens stands on a background of its own, and a display's settings are grouped.
- The graph of a stock, a coin or an exchange rate shows its prices on the right and its times below: hours, weekdays, months or years, whatever fits the time it covers. A small widget keeps the plain graph.
- Every graph can be bars, an area or a line; stocks, coins and exchange rates have candlesticks too, and start with them.
- The weather summary shows what it feels like, the chance of rain, wind and humidity, and the coming hours, each with its temperature on its bar, its weather and its time.
- Lists have a List type: list, horizontal list, grid or table, whichever suit what they show.
- Drives, device batteries and Bluetooth devices have new layouts with thick bars: cells, one line each, a standing bar first, or columns as high as the card.
- Network adapters show a graph for each adapter, beside its name or side by side.
- One Bluetooth device shows its battery as a bar over the whole card, filling from below, or as a gauge.
- A Density setting for lists: regular, compact or dense rows.
- Grids of items use cells like the desktop's icons, in small, medium or large, with their name or as icons only.
- Every widget can stand on a card or be transparent. In a transparent list, each item gets a small card of its own.
- Fences have their own item size and style, background and text colour, and can show their icons as a grid, a list or a horizontal list.
- Every list widget has a title bar: fences, folders, recent files, contacts, mail, tasks, notes, the calendars, the scratchpad, the feed, the forecast, notifications, the clipboard, habits, the mixer and the lists of devices, drives, adapters, processes and apps. Where a search helps, it has a search button.
- A title bar can stand at the top or at the bottom, or be hidden.
- Every widget with a title bar can roll up to it with a click. It is off until you switch it on for a widget.
- Rolled up, a title bar says a little about what is inside: the icons a fence or folder holds, unread mail, the number of contacts or notes, tasks due, drives, connected devices, the next days' weather.
- A scratchpad can have a name of its own.
- Dragging an icon in a fence makes room for it straight away: the other items slide aside and show where it will land.
- An icon dragged into a fence takes the fence's size, style and colours as soon as it is over it.
- Escape cancels a drag on the desktop and puts everything back.
- File query, an experimental widget: every file whose name matches, such as all PowerPoint files, in the folders you choose.
- The gallery marks widgets that are experimental.
- Tasks can show several accounts and lists, and the lists on this PC, together in one widget.
- Each account has switches for mail, calendar, contacts and tasks, so you can turn off what you don't want synced.
- Every widget can be resized in every direction, from a tiny square to the whole screen. It shows what fits and uses the room it gets.
- A view is one arrangement. On a screen of another size it is scaled to fit, with every widget still on the grid.
- Readings such as processor, memory, network and stocks can draw their history behind or below them, as an area, a line, bars or candlesticks.
- Stocks show the company's logo.
- New widgets: Disk read, Disk write, Screen time apps and Habit history.
- Clock, date, timers, volume and brightness have new styles: a thin row, a row or a tile.
- Smooth graphs, a new motion setting: live graphs glide from one reading to the next, and lines are drawn as curves.
- The General settings have the notes of every version, in About under Versions.
- Dates and times in the settings can be picked from a calendar and a clock, or typed.
- A rolled-up fence takes a desktop icon dropped on its title bar.
- Row dividers, on the Appearance page, show in every widget that lists rows: contacts, drives, mail, files and the rest, in a list of any density and in a table.
- Icons on the desktop can be renamed with a slow second click on the name, and Tab goes on to the next one.
- Links in a note: Ctrl and a click opens one, or a right-click.
- Photos, videos and documents on the desktop show a small picture of what is in them.
- F2 with several icons selected renames them all, numbered.
- Alt+F4 on the desktop opens the Windows shut-down dialog. Ctrl+D deletes and Ctrl+R refreshes, as in Explorer.

### Changed

- A new Top processes widget starts as a table. The ones you have keep their look.
- New widgets start at a smaller size: a bar is slim, and gauges, the sun, the moon and the music player no longer begin oversized. A new day calendar is taller, so a whole day fits. Widgets on your desktop keep their size.
- The bar that opens when you select text in a note is one low row with the common formats. All formats are in the right-click menu.
- That bar stands above the selected text or below it, never on it. It moves along while you select on, and stays open after a format.
- In edit mode the line that leaves it is called Done, with a check mark, in every right-click menu.
- An analog clock no longer writes the time under its dial: the hands tell it.
- Time format, start of week and temperature unit are set on the widgets that show them, marked as a setting for all widgets.
- Time format, start of week and temperature unit are set on the widgets that show them, marked as a setting for all widgets.
- The week shows events that last whole days in one low row under the days, a single bar over all their days. Beyond two rows a day says how many more it has. A week without any gives all the room to the hours.
- Text has two inputs, Header and Body: neither changes the other, and either can stay empty. A double-click on the header or on the text types over that one in the widget. What was typed before is the body.
- Appearance is one page: pick a style from its light and dark picture, then make it yours with the mode, the accent colour, how solid the cards are, their corners and the text size. Fonts, borders, lists and motion are under More.
- Focus session, pomodoro, stopwatch and alarm say when they end in the title bar, with their buttons beside it; under it stands the bar alone.
- A widget's styles open from one line on its Layout tab.
- File query lists files as it finds them and says how many folders it has searched. It is faster, and a new, renamed or deleted file shows at once, however many folders it looks in.
- One click on a headline in News opens it, as in the mail list. It took a double-click.
- While the Appearance page or a widget's Appearance tab is open, the grid and the corners are hidden, so the widgets can be seen as they will look.
- Stocks and exchange rates show the change right after the name, and the price with its currency at the right.
- The System and Devices tabs of the widget gallery show every widget in every style, side by side. Single readings such as CPU temperature or battery cycles are there too.
- The widget gallery is laid out anew: every widget stands there in all its layouts, side by side, and no extra title stands over one that already says its name.
- The gallery also shows the small widgets that say one value, such as humidity, the UV index, sunrise and moonrise.
- Refresh on one widget now refreshes all widgets on all screens, those with a warning first.
- Themia uses less memory: after the widget gallery, edit mode or another view it gives back what it no longer needs.
- Themia uses less of the processor. Widgets covered by a window are not redrawn until you see them again, and with the PC locked or the screen off they rest.
- The list of running programs is read every 5 seconds, not every second, and so are the busiest programs on the CPU and memory widgets.
- Right-click menus look alike on every widget: icons on top, always in the same places, then the few lines that are this widget's, then Edit mode, Add widget and Desktop. What a widget cannot do is greyed.
- A right-click on an item in a widget also has the widget's Refresh and Settings.
- The desktop's own menu is one line, Desktop, in a widget's menu, and Show more options is there for files and folders only.
- Right-click menus no longer repeat what a click does or what is in a widget's settings, such as Open Task Manager, the mail folder or the camera's rotation.
- A selected widget no longer shows through its settings.
- A widget's Alignment stands on the Layout tab of its settings.
- In edit mode, a click selects a widget and a second click opens its settings; another click closes them. They no longer open by themselves.
- While you move, resize or place a widget, the edit bar and the grid step aside: only the grid around that widget and its corners stay.
- Edit mode fades in and out, with the bar sliding in from the top.
- Rename in a widget's right-click menu is an icon in the top row.
- A Header's title can be changed right where it stands: with Rename in its right-click menu, or a double-click on it.
- A time is picked on a clock dial: the hour, then the minutes. It can still be typed.
- The calendar for picking a date is larger, and a click on its title shows the months and then the years.
- An alarm's switch and a focus session's Start and End are in the title bar, on the right.
- A click on the clock no longer opens Windows' Clock app.
- Switching views answers at once: the new view starts to appear with the next frame instead of after a pause, and is complete sooner.
- Startup, unlock and view change animations run as a wave across the screen, from the side of the view you go to. Joined widgets move together.
- The size and layout of desktop icons are set where Windows has them: right-click the desktop, then View. They are gone from the General settings.
- Importing settings asks with what changes alone, without the notes under it.
- The contact widget has a title bar with the name, job and company, and two large buttons with the number and the address that call or write. It shows no initials any more, and says the same at every size.
- The menu of a person lists all their numbers and addresses.
- A note looks the same while you read it and while you write in it: the text takes its style as you type, the signs for it stay in a fainter colour, and nothing moves when you click into it.
- Widgets always stay where they are outside edit mode; only desktop icons can be moved, selected and deleted there. The Lock widgets setting is gone.
- The empty part of a gauge or progress bar is plain; its sections get their colour only when the value reaches them.
- The clock's seconds are switched on the Layout tab itself, no longer inside Details.
- Stocks and exchange rates look like the system widgets: the price and the change in the title bar, the graph below as candlesticks, bars, an area or a line.
- The Recycle Bin is one bar that shows how full it is, with the number of items and the size in the title bar. It no longer lists its items: a click opens the bin.
- Clipboard and Notifications show the same rows at every size, also in a small card, and the title bar says how many there are.
- A notification is its app's icon, its title, its message and the time. The app's name is no longer repeated, and a compact list with one line each takes the place of the table.
- A quote shows who said it in the title bar, and the quote fills the card. It no longer lists the quotes to come.
- In a text, the first line is the title bar and the rest fills the card.
- A header is as large as other title bars and grows with its card's height. An icon fills its card.
- Volume, brightness, the mixer, the audio visualizer, the gallery and the video stream look like the system widgets: a title bar you can move or hide, one thick bar to drag with the icon of what it changes, and nothing on top of a picture or graph.
- The calendars look like the system widgets: the title bar says the day, week or year and one short figure, and the rest is the calendar.
- The calendar's day is a list like the agenda, with the times in a column, free time between events, a line for the time now and a Join button at online meetings. It can show online meetings only.
- The calendar's week shows each event with its start and name, or as blocks. You set when its day starts and ends, on a clock face or typed, and the days it shows. The week strip is a bar chart of how booked each day is.
- The agenda shows each event as its name over its time and place, in one size.
- Next meeting is now Next event. Its title bar says when it is and how long until then; the card shows its name, place, organizer and notes, with Join. Events that last all day count too.
- Forecast says when it stays dry at the right of its title bar, and the rest of the card is the days alone.
- Weather summary, rain, air quality, sun and moon look like the system widgets: the title bar says it, the rest is one large graph.
- Single values of the weather, the air, the sun and the moon share the look of the system's single values, with a graph of the value on larger cards.
- The alarm, countdown, stopwatch, pomodoro and focus session look like the system widgets: the time in the title bar, the buttons below it and one large bar. The alarm's bar is its week, the stopwatch's a bar for each lap, and a ringing alarm shows two large buttons.
- Now playing has the same title bar as other widgets, with the song and its time, and a large progress bar you can drag. The title bar can be hidden.
- Screen time has six styles: 7 days, a bar or a gauge against your usual day, 7 days with your usual as a line, 30 days, and days split by app. Click a day to see its time.
- Screen time apps has six styles: icons and bars, columns, a list, a split bar, a split gauge and areas. Each app has the color of its icon.
- Habit tracker has four styles: a list, a list with the last week, a list with each habit's run, and big checks.
- Habit history has four styles: squares, a row per habit, dots, and blocks per day.
- In a bar chart, each bar is one update.
- System widgets are simpler: they share one text size and spacing, the title bar says the values and the rest is the graph.
- The Appearance page has tabs: Theme, Cards, Items, Text and Motion, with the live preview above them.
- Microsoft and Google accounts show their own logo.
- What a setting opens is indented the same everywhere, and the names of a choice's options line up.
- How often weather, stocks, feeds, mail, calendars and tasks refresh is now set on the widgets themselves, marked as a setting for all of them; the Updates tab is gone.
- Every kind of source offers the same row of refresh intervals, from every minute to every day, as far as its service allows.
- Uninstall Themia is one button that asks once, with a choice to keep or delete your data.
- Versions, in About, is a short list: every version opens and closes and shows its main points.
- A stock's graph is green while the price is up and red while it is down; an exchange rate's graph does the same.
- Mail and Notifications as a Grid show their entries as icons the size of desktop icons, with Item style and Item size on the Layout tab, as Contacts does.
- Mail, contacts, tasks, calendars and meetings share one way to choose accounts, and show all of them unless you pick some.
- The General settings are in three tabs: General, Licence and About. The language comes first, your data is at the end of General, and Versions and Data sources open in About. Texts that only explained are gone.
- Support and Privacy policy are entries of their own under About.
- Settings you change in steps, such as how often the weather updates, are sliders.
- Settings that follow Windows say so by name, with what Windows says now, such as Windows (24-hour).
- Lists hold everything and scroll. The size of the widget alone decides how many rows you see, so the settings for the number of rows, people and articles are gone.
- A widget's settings are in three tabs: Content, Layout and Appearance. Background, card or transparent, comes first on Layout.
- A widget keeps its size when you change one of its settings.
- A widget is never made lower than you sized it. A list shown as one line of items, for example, keeps its card and leaves the room under the line empty.
- An open fence no longer shows how many items it holds, and a fence of icons alone shows no name when you point at an icon.
- A transparent widget's title bar has no line under it.
- In a wide fence shown as a list, the whole row can be clicked and dragged, not only its left part.
- Displays: a display's card starts with "Show Themia here"; switched off, it shows nothing else. The view bar is one switch with its settings under it, and with one view nothing asks which view to show.
- Views: "Show on this display" is a button on the view's head, and its icons are a searchable list in its card.
- Accounts: every way to add an account is a card that opens. A server's own fields stand under "Set the server myself", and the port is a number box.
- Appearance shows only settings that do something: a border's lines only with a border, the glass's only with Liquid glass, the frost's only while Blur behind widgets is on. A setting switched off from elsewhere is greyed and says why.
- Appearance has fewer groups: Theme and colours, Widget cards and Surfaces. "Divider strength" is now "Line between cards", under Glass.
- Motion: no Length or Play it now while a style is None. With Windows' animation effects off, every line is greyed and says so.
- Lengths of time in the settings, such as an alarm's snooze, a focus session or a Pomodoro phase, are one box with its unit and - / +. Volumes, time spans, chart spans, refresh times and rotations are sliders.
- A folder, a file or a picture in the settings is one box you can type in, with a Browse button.
- A fence's name, an own icon's name and a feed's address are typed in their rows. A new feed is added in a box under the list.
- A greyed line in a widget's settings says why.
- A reading's Chart type and span stand on its Layout tab, under the style that draws them.
- The search over icons that are not on a view is the same search box as everywhere.
- A setting that would do nothing is hidden or greyed out. A transparent widget no longer offers a background picture, for example.
- A stock you own shows what you hold as its main number, with the price smaller in the same item.
- Stocks and exchange rates are one widget, with the chart built in.
- Graphs of two readings, such as disk read and write, show each in its own shade.
- Recent files looks and works like the Folder widget.
- Mail's preview is switched on and off with the other things each item shows.
- The search button turns into a cross while you search. Press it to clear and close the search.
- The calendar's month, week, day, year and agenda are widgets of their own.
- Transparent widgets have no padding, so they line up with what is next to them.
- Mail, calendar, contacts and meetings open their app or page only when you click an item, not anywhere on the widget.
- The row for adding a task always stands at the bottom of the list, and its text keeps its style when you click it.
- The page your browser shows after a sign-in says clearly whether it worked.
- Desktop icons are shown without the shortcut arrow.
- A widget that cannot show its data says why, and offers a button where you can do something about it.
- The app layout editor uses the same inputs as the settings pages. Click a pane in the picture to choose it; what it opens (app, web address, file or folder) is set in the rows below.
- In the app layout editor, Escape first closes what is open on the page, then the window. Clearing a pane keeps the kind of thing it opens.
- About in Settings lists where data comes from, each source with a link to its site: weather, air quality, exchange rates, stocks, coins, Bing's photo of the day and the public address. Widgets' settings no longer do.
- Row dividers is greyed, with the reason, while widgets are transparent and no list has rows that touch.
- Stock: Shares owned is a number box with minus and plus buttons.
- Greyed settings dim their icon as well as their words.
- A setting that opens in place keeps showing its value while open.
- Desktop icon size is listed Small, Medium, Large.
- The lines of an own icon's Target line up.
- The box that looks up a contact's person says Search.
- A rolled-up widget always shows its full title where it fits; the small overview beside it shows fewer icons instead.
- A fence's Name contains box shows an example.
- Long paths in the settings show the file or folder name, with the full path as a tooltip.
- Colour settings have an icon like the settings around them.
- An item held over a rolled-up fence's title bar is shown as an icon under the pointer, so the title stays readable.
- Drag a desktop icon with the right mouse button and Themia asks what to do where you let go: copy, move or create shortcuts, also in a fence.
- This PC and the Recycle Bin can be dragged from the desktop into a folder or another program.
- Add widget and Add icon open at once, and at once again the next time.
- Themia leaves far less graphics memory in use after you edit, move a widget or open the widget gallery.
- Small cards that show one system reading, such as the CPU temperature, use less of the processor.
- Brightness uses less of the processor. A change made with the monitor's own buttons shows within five seconds, or at once when you point at the widget.
- The list of running programs uses less of the processor.
- Folder and Music rest while nobody can see them, and Folder no longer redraws when only hidden files change.

### Fixed

- The widgets stay behind your windows, after sleep and closing the lid too, also when another program has a desktop window of its own.
- The corners show again around what you drag after a display was gone for a moment. The edit bar and the grid are back on that display too.
- The search for a currency works: it said Searching… and never showed a result. Find a currency by its code, its name, its sign or a country, such as CHF, franc or Switzerland.
- An exchange rate can be typed as a pair, such as EUR/CHF. Picking the currency of the other side turns the pair round.
- The search for a time zone shows its results again.
- With Bulgaria as the Windows region, exchange rates start from the euro.
- A widget keeps its size while you move it, and goes one grid line at a time over the whole screen. With a taskbar or a dock shown it could grow and shrink on the way, or skip a line.
- The arrow keys move a widget past the edge of the taskbar instead of stopping there.
- What another widget points at no longer looks as if the pointer were on it.
- Text you select in a note stays marked while the bar or the right-click menu is open.
- Right-click menus with icons at the top appear at once, with their line and all entries.
- Files dragged from the Desktop folder in File Explorer onto the desktop no longer end in a message about the same destination: they get their icon where you drop them, or it moves there. The files stay as they are.
- Ctrl+Z on the desktop takes back a file moved there by dragging, too.
- The forecast as a table keeps its title bar down to one day; it hid from 120 high.
- Typing in a Text widget moves nothing: every line stays where it was read.
- A list keeps its title bar and its look down to one row: drives, processes, mail and the others no longer change to their small look while there is still room.
- A table keeps its columns: how many there are and how wide they are follows the width of the widget, no longer what its rows say at the moment. This goes for every table: processes, drives, devices, network, contacts, mail, files and the forecast.
- The first few percent of a progress bar follow the round corner of the bar; they stood out over it. This goes for every bar: timers, meters, lists, music and desktop icons.
- Bars, gauges and graphs have sharp edges at every display scale, and all columns of a graph end on one line. A bar that has hardly begun can be seen.
- What is selected in a widget is let go when you click on the desktop, on another widget or in another app. The lists of files kept theirs.
- Settings that changed nothing are gone: Item background and Item text where a widget has no items to colour, Scale on a fence, and the words of the Bluetooth list in a kind of list with no place for them.
- Volume mixer: each app is its icon, and its slider has the room the name took. Point at an app to read its name.
- Volume mixer: Only apps playing now hides the silent apps. They stood under the others as long as there was room.
- Item text colours the files a fence finds, not only the desktop icons in it.
- Changing the background of Screen time apps no longer ends Themia.
- The small month of the date widget follows Alignment: it stood in the middle whatever was chosen.
- Every text of the app is translated into all 40 languages: about half of them were still English. Many of the older translations are corrected.
- In Arabic, the weekdays under an alarm are no longer the same two letters seven times.
- In Arabic, Persian and Urdu, the bars of an alarm stand over their own days.
- Your layout and settings are no longer lost when another program holds the settings file while Themia starts.
- Screen time no longer starts from zero after its file could not be read once.
- Desktop icons on a screen where Themia is switched off are shown on another screen instead of nowhere.
- The agenda shows an event over several days under each of them, and tomorrow with its date.
- The clock can be set to a plain offset: search for UTC or GMT, for example UTC-12.
- Searching for "St. Louis" offers the city first, not a village of the same name.
- An own desktop icon that could not be loaded once is tried again instead of staying empty.
- Themia works behind a company proxy that asks for your Windows sign-in.
- Appointments of CalDAV calendars in places that changed their clock rules, such as Alberta, no longer stand an hour late.
- The clock shows the right time for cities in Alberta, British Columbia and Manitoba after their change of rules.
- Text is readable with every style and every colour, in light and in dark mode. Midnight in light mode was black on black, Paper in dark mode white on white.
- Add a view shows real pictures of the views it offers; it stayed on an icon.
- A right-click menu is never see-through for a moment when it opens; its ground is there from the start.
- What is in a fence follows at every step while you resize the fence, not only when you let go.
- The animation between views starts where you clicked, or always from the same corner when you used the keyboard.
- Updating from 1.0.1 keeps your desktop: views, widgets, where they stand, their settings and your look. The Character and Divider widgets are no longer part of Themia; other widgets that were replaced become the new ones. Your old settings file is kept beside the new one.
- The forecast shows its days as the same rows in every small card, each with its temperature. While it loads or has no network, it says so in the middle of the card, with a button to try again.
- The forecast's temperature curve and grid keep their look in lower cards.
- The clipboard keeps its rows in small cards, and a tiny one says how many entries there are.
- News in a narrow card shows its newest headline, not only how many there are.
- The warning icon for old data no longer hides the weather, is no longer cut off, and shows in small list cards too.
- With Smooth graphs on the graphs keep one speed instead of stopping before a late reading.
- The time a graph covers now changes the graph. PM10, PM2.5, ozone and the weather values show all the hours you choose, also on small widgets; two days looked like one before.
- CPU, memory, GPU, disk, network, ping and battery graphs show the whole time span you choose, from one minute to an hour. Automatic, the new default, shows the latest readings as before.
- The time span is offered only where a graph shows it: no longer on the UV index, the air quality index or a gauge, where it did nothing.
- The graphs on the CPU, GPU, network and ping desktop icons and of the network adapters move on with every reading; they stood still every other time.
- Average, fastest and slowest ping and jitter draw their graph again; it was empty.
- Number weight now changes the numbers of every widget, small ones and those in title bars too, and no longer changes words such as the weekday.
- A right-click on a selected widget or fence in edit mode keeps it selected and opens its menu, with several selected too.
- Turning off Figures of one width no longer closes Themia.
- Changes to the font weights, letter spacing and figures reach every text on the desktop; some kept the old look before.
- Themia no longer freezes when Windows changes its colours or theme at a bad moment.
- Habits as large checks stand apart: a name no longer touches the check under it.
- Edit mode has its icon in every right-click menu.
- Small power buttons all show their icon; Lock and Sleep showed their name instead.
- Going from Add widget to Add icon no longer freezes Themia on some screens.
- The search box in Add widget and Add icon keeps its full width where there is room for it.
- A note no longer stays in memory after you switch to another view.
- Every click on the selected widget opens or closes its settings; a quick second click was ignored before.
- An icon dropped into a fence no longer looks selected after a click elsewhere.
- A click outside Add widget or Add icon closes it.
- While you move a widget in edit mode, the widgets near it show their corners again.
- The grid in edit mode is fainter while nothing is moved.
- In a fence's list, a drive's or a device's bar is shown again.
- One click is one change on every switch: quick settings, mute, play and pause, alarms, task and habit checks, and the switches in Settings. Two quick clicks count as two, and a switch no longer jumps back while Windows catches up.
- The scratchpad in full screen has the background of its card. Escape leaves it.
- On some screens the blurred wallpaper behind widgets was too dark along the right edge.
- A link in a note that is scrolled down opens again with Ctrl and a click.
- With Use my location, widgets no longer show a warning while your location or the first weather is still loading. If location is turned off in Windows, the widget says so and opens the setting.
- Typing in a search or a settings box no longer loses letters or puts the old text back while the widget updates in the background.
- A folder shown as a grid no longer freezes Themia at some sizes.
- Themia no longer freezes for good with the widget gallery open or a widget of files shown as a grid on some screens.
- A calendar widget no longer makes the whole desktop stop updating at some screen scales.
- Narrowing a list of files no longer breaks it.
- A widget that cannot be drawn shows its error instead of freezing the desktop, and Themia starts itself again if it ever stops drawing.
- On a transparent background, gauges and progress bars start right under their title.
- Night light no longer says "Blocked by Windows" on newer versions of Windows 11.
- Switching views no longer uses a little more memory each time when a view has a folder, recent files or a small music widget.
- With Add widget open, a click on the selected widget's name in the bar opens its settings at once.
- Pause during full-screen apps works for each screen on its own: a video or game pauses the widgets of the screen it covers, those on your other screens go on, and clicking on another screen no longer brings back the ones behind the video.
- A full-screen app is noticed when it starts, ends, is minimised or leaves full screen, without another click. A maximized window does not count as one.
- A running Pomodoro goes on and rings while its screen is paused.
- Use my location answers at once: it says that it is finding your location, looks again when you switch it on after it found nothing, and works on several selected widgets that differ.
- A desktop icon dropped on a folder, a program or the Recycle Bin on the desktop goes there.
- What you paste or create from a fence's menu lands in that fence.
- Ctrl+Z after pasting several files takes all of them back.
- Renaming an icon on the desktop works when the same view is shown on two screens: the name box no longer closes by itself.
- A click elsewhere while renaming keeps the new name instead of dropping it.
- The name box opens every time after New folder.
- Ctrl+Z works right after deleting an icon, after copying and pasting a file on the desktop, after changing only upper and lower case in a name, and after renaming an icon of your own.
- A renamed icon keeps its place, also in a fence.
- Emails from the new Outlook, attachments from web mail and files from older programs can be dragged onto the desktop.
- A file saved to the desktop right after deleting something there shows up at once.
- Copying something while cut files are still being moved no longer loses the copy.
- Themia no longer stops for a moment every minute while contacts refresh or the network adapters are read.
- The numbers in a system widget's title bar keep their place while they change.
- Widgets could start paused although Themia had started well the times before.
- After safe mode, widgets you started one by one no longer come up paused again.
- Tasks no longer opens the web page of your task service.
- If Windows shows its own desktop icons over Themia's, a click on the desktop hides them again.
- Widgets no longer fight with a full-screen app for their place behind it.
- A desktop icon in a fence could show an error instead of itself after a start.
- Bars in a graph that has just begun are no longer too wide and no longer overlap.
- Rolling up a fence with a click could not be switched off.
- Pomodoro: opening one phase no longer opens every phase of the same name.
- A reading drawn as a gauge no longer offers Trend, which did nothing there.
- An icon dropped in the empty room of a fence, below its items, now goes into the fence.
- Row dividers start and end at the card's inset or at the row's text. In lists such as Tasks both choices used to run from edge to edge.
- Several widgets selected with different values: a slider no longer shows one widget's value.
- The Folder's card in the widget gallery shows its sample files from the start and never reads a folder of this PC.
- Lists in the widget gallery and in the ready-made groups no longer end on half a row under their new title bar.
- Searching the clipboard finds words anywhere in a copied text, and no longer matches its character count.
- Searching notifications reads the whole text of each one.
- Sliders with steps show a tick for every step, and the thumb stands on one.
- Buttons inside an opened setting line up with the names around them.
- A rolled-up widget with its title bar at the bottom stands at the bottom of its place, where it can be clicked. Before, it was drawn at the top.
- Renaming an item in a folder's grid no longer makes its name thinner and narrower.
- Text you edit in place (a rename, a title, a new task) no longer jumps by a pixel when the box opens.
- Renaming an item in a folder's grid no longer nudges its icon at 100 % display scale.
- The warning sign of a calendar, contacts, tasks, mail or feed list that could not be refreshed stands in line with the other icons in the title bar.
- The calendars' back and forward arrows stay in the title bar at every size; an arrow with nowhere to go is greyed out.
- The agenda's day headings no longer light up under the pointer, since clicking them does nothing.
- An agenda with nothing coming up says so in the middle of the widget.
- When a widget is taller than its one item, only the item lights up under the pointer, and only a click on the item opens it.
- The Contact widget asks you to choose a person, with a Set up button, instead of showing an empty "--" entry.
- In lists that update all the time, such as Network adapters, the entry under the pointer stays lit.
- An empty Recent files list says "Nothing opened recently" and a File query without a match says "No file matches", instead of "This folder is empty."
- Tasks over all accounts shows each task's list name in small type after its title.
- Japanese mail in the older ISO-2022-JP encoding shows its text instead of signs such as "$B%[%C".
- A program opened from a desktop icon, a fence, a folder or a shortcut starts in its own folder, as it does from Explorer.
- iCloud and other CalDAV accounts list all their calendars by name, where only one with a cryptic name was offered.
- Shift+click in a note you are writing extends the text's selection. It used to select the widget, and the arrow keys then moved the desktop's selection.

### Removed

- Open config file is gone from the Data settings. Export settings saves the same file wherever you want it.
- Opening a rolled-up widget by pointing at it. Click its title bar instead.
- The setting that shows a stock market's opening hours. They are in the tooltip.
- The Character, Divider, CPU cores and GPU engines widgets.
- The Week planner. The calendar's week shows the same days.
- The list of meetings. The calendar's day shows them; a list you placed becomes a day.
- Daily and app limits in Screen time.
- The link to Windows' regional settings.
- Small widgets that the larger ones now cover, such as CPU load, Memory in use and Battery charge.

## [1.0.1] - 2026-12-07

Themia can be installed from the Microsoft Store.

### Added

- The Character widget: Mochi and Bolt, who play with the mouse.
- A Transparent style for widgets, beside the card.

### Fixed

- Version 1.0.0 could not be installed from the Store.

## [1.0.0] - 2026-12-07

The first version in the Microsoft Store, built from scratch for Windows 11.

### Added

- Widgets on the desktop itself: on your wallpaper, behind your windows.
- Time: clocks in several styles, date, alarm, stopwatch, countdown, Pomodoro and focus sessions.
- Weather: now, the coming days, rain in the next hour, air quality, sun and moon.
- Your day: calendar, week planner, next meeting with a Join button, mail, tasks, contacts, notes and habits.
- Your PC: processor, memory, graphics, disks, network, ping and battery, with live graphs, and the programs using the most.
- Files: folders, your newest files, drives and the Recycle Bin.
- Desktop icons can stand among your widgets, and fences keep them together in boxes with a title.
- Sound and controls: now playing, volume, a mixer for each app, brightness, Wi-Fi, Bluetooth, night light and other quick settings.
- More: stocks, exchange rates, news feeds, screen time, quotes, pictures, video streams, clipboard history and notifications.
- Accounts: Microsoft 365 and Outlook.com, iCloud, mail over IMAP, and CalDAV and CardDAV servers.
- Edit mode (Ctrl+Alt+W): add widgets from a gallery, drag them, resize them and line them up on a grid.
- Widgets that touch join into one panel. Select several to move, resize or set them together.
- Views: several desktops to switch between, and a different one on every display.
- Looks: ready-made presets, or your own colours, transparency, borders, corners and fonts, in light and dark.
- Point at a day, an app or a moment on a graph, and the other widgets highlight it too.
- Your settings can be exported to a file and imported again.
- Available in 40 languages.
- Free with every widget, for up to 20 widgets and 2 views.
- No ads, no tracking and no Themia account. Mail, calendars and tasks go straight from your PC to your provider.

### Removed

- The GitHub, Claude usage, Mood tracker, calculator and web search widgets, the tray icon and the anonymous usage data.

## [0.15.1] - 2026-08-11

### Fixed

- Email previews now show the message text instead of raw formatting code.
- The todo list keeps loading when Microsoft temporarily limits requests, instead of showing an error.

## [0.15.0] - 2026-08-10

### Added

- Mood Tracker widget: log how you're feeling and watch it over time.
- Sun & Moon rebuilt around a day/night arc, with place search and a labelled sun path.
- Notes formats markdown as you type, with a formatting bar in the widget header.
- To Do gained a Today list that gathers what's due across all your lists.
- Pomodoro plays an alarm when a phase ends, with nine ringtones to choose from.
- Shortcuts show real platform icons, a recycle bin count, and a proper add window.
- Pop any widget out into its own window straight from its header.
- New Reduce effects toggle for a lighter, calmer look.
- Habits can be dragged to reorder, and more of them fit before scrolling.

### Fixed

- Per-monitor display settings were saved against the wrong screen, so changing a display's view bar, scale or assigned view did nothing.
- Themia no longer leaves a trail of tray icons behind.
- Dismissing the update notice now actually hides it.
- Screen Time's daily limit and switch count were missing from the default doughnut view.
- A group's collapse arrow was dead while arranging widgets.
- Settings no longer rebuild the whole panel every time you change something.
- Themia recovers from WebView2 crashes instead of closing, and no longer quits when its windows briefly vanish.
- Sun & Moon draws the sun's real path and keeps its times right around midnight.
- Pomodoro alarms are level-matched so none of them clips.
- Power, Stocks, Shortcuts and drag-and-drop polish throughout.

## [0.14.0] - 2026-07-21

New Screen Time and Claude widgets, support for corporate proxies, one-click design presets, and a big translation and polish pass.

### Added

- Screen Time widget: see how long you spend on your PC, with day-by-day history.
- Claude widget: check your Claude usage at a glance.
- Works behind corporate proxies now, with automatic PAC/WPAD detection.
- Design presets: pick a whole look in one click, or fine-tune your own.
- App is now translated into Simplified Chinese.

### Fixed

- Much more of the app is translated across every language.
- Settings panels no longer lag while you type.
- Email (IMAP and CalDAV) is more reliable, with correct counts.
- Calendar, multi-monitor and accent-color polish throughout.

## [0.13.1] - 2026-07-01

IMAP email reliability fix.

### Fixed

- Email (IMAP) loads reliably on stricter mail servers, with correct message counts and safer actions.

## [0.13.0] - 2026-07-01

Calendar polish plus GitHub, Folder, Email, CPU and Gallery fixes.

### Added

- GitHub widget: filter and sort pull requests by state and order.
- Folder widget: filter by several keywords at once, separated by commas.
- Calendar scales more cleanly across widget sizes, with clearer times and titles.

### Fixed

- Calculator now evaluates expressions again, instead of showing "Error" for everything.
- Calendar no longer shows "Invalid Date" for timed events in some time zones.
- Calendar updates right away when you switch months or click Today.
- CPU widget shows the real clock speed instead of being stuck at 0 GHz.
- Custom accent colors now apply correctly, even from unusual hex values.
- Email (IMAP) now shows fetch errors instead of failing silently.
- Gallery slideshow no longer swallows the spacebar while you type.
- Backspace and other keys pass through correctly to widget text fields.

## [0.12.2] - 2026-06-11

New startup animations, steadier right-click menus, and folder icon and network fixes.

### Added

- New widget startup animations, including hyperspace and hacker.

### Fixed

- Folder icons now load reliably at startup, with no more occasional blank icons.
- Right-click menus are steadier and no longer flicker.
- Network widget no longer counts packet-capture adapters in its traffic totals.
- Performance improvements and visual polish.

## [0.12.1] - 2026-06-08

Quit from Settings, Back/Forward in the Settings window, and optional anonymous usage data.

### Added

- Quit Themia directly from Settings.
- Back and Forward in the Settings window: use Alt+← / Alt+→ or your mouse side buttons.
- Optional anonymous usage data to help improve Themia, anonymous only (no personal data, emails or files), on by default and easy to turn off in Settings.

### Fixed

- Opening "Manage connections" from a widget now shows all your connected accounts, not just that widget's type.

## [0.12.0] - 2026-06-08

More resilient startup, reliable per-screen sync, and a smoother Folder drag-out.

### Added

- Different widget startup animations.
- Polish across several widgets and the gallery.

### Fixed

- Recovers gracefully if it fails to start several times in a row.
- Pasting or cutting a widget over another no longer drags the one underneath.
- Per-screen settings, views and design now sync reliably across windows.
- Stale data or errors no longer flash when switching accounts, feeds or locations.
- Email, calendar and contacts handle Microsoft rate limits gracefully.
- Dragging files out of the Folder widget now moves them, like Explorer.

## [0.11.0] - 2026-05-17

German and Spanish translations, desktop "throughshine", and a welcome tour for new users.

### Added

- App is now translated into German and Spanish.
- Welcome tour for first-time users.
- Desktop "throughshine": widgets can let the desktop show through.
- Redesigned settings modal and menus.
- Edit-mode right-click menu on widgets.
- User-programmable custom widget.
- Game mode pauses widgets while a fullscreen app or presentation is active.
- Folder widget: choose single- or double-click to open.
- Folder widget can hide Windows-hidden files.

### Fixed

- Reworked widget click and window passthrough handling.
- Shortcut widget polish and drag-and-drop improvements.
- Edit mode no longer turns itself on at startup.
- Widgets on your main monitor survive Windows "Show Desktop".
- Undo across multiple monitors is now reliable.

## [0.10.4] - 2026-04-23

Faster autostart and a screen-switcher loading fix.

### Fixed

- Faster startup on login.
- Screen switcher now loads correctly on app launch.

## [0.10.3] - 2026-04-22

Redesigned Settings, Google sign-in and per-screen visual settings.

### Added

- Redesigned Settings window with a clearer layout.
- Google sign-in for connected accounts.
- Provider logos on widget picker cards.
- Contacts widget: header bar, refresh action and brand logos.
- GPU widget shows dedicated and shared VRAM, like Task Manager.
- Per-screen visual settings (each screen can look different).
- Undo support for layout changes.
- More generous limits on the Free plan.
- Many widgets now resize cleanly at small sizes.

### Fixed

- First file in the Folder widget no longer shows a blank icon.
- Music widget uses noticeably less CPU.
- Ctrl + X / C / V / A keep working outside the widget area.
- Right-click submenus position correctly when UI scale is changed.
- Folder widget refreshes immediately after deleting a file.
- Email widget shows an empty state when no account is selected.
- Connected accounts now appear in a stable order.

## [0.10.2] - 2026-04-19

Folder widget CPU and polling fixes.

### Fixed

- Folder widget no longer spikes CPU when watching busy folders.
- Polling and image download issues resolved.

## [0.10.1] - 2026-04-14

Per-screen design overrides and new branding widgets.

### Added

- New Themia branding and color swatch widgets.
- Per-screen overrides for background, widget background and blur.
- Folder widget: choose item size (XS / S / M / L).
- "Screen Settings" shortcut in the desktop right-click menu.

### Fixed

- Theme switch now updates colors instantly.
- Upgrade button takes you straight to checkout.

## [0.10.0] - 2026-04-13

High-resolution Folder icons and a configurable accent color.

### Added

- Folder widget uses high-resolution Windows icons.
- Rename files directly in the Folder grid view.
- Configurable primary accent color.
- Screen settings moved into the sidebar.
- Larger settings modal, easier to read.

### Fixed

- Memory leak and slowdowns in the Folder widget.
- Double-clicking a file now opens it in your default app instead of Explorer.
- Widget windows no longer flash above other apps.

## [0.9.0] - 2026-04-12

Per-screen wallpaper, blur and drag-from-browser support.

### Added

- Per-screen wallpaper.
- Configurable background blur.
- Duplicate screen from the context menu.
- Drag images from Chrome (and other browsers) straight into the Folder widget.
- .lnk and .url shortcuts open their target when double-clicked.

### Fixed

- Gallery widget no longer freezes the UI on first load.
- Removed the broken stocks currency selector.

## [0.8.1] - 2026-04-12

"Up to date" indicator and a theme fix for the screen switcher.

### Added

- "Up to date" indicator in Settings → Updates.

### Fixed

- Screen switcher now follows the selected theme.

## [0.8.0] - 2026-04-12

Todo widget tasks and a refreshed Settings window.

### Added

- Todo widget: create and delete tasks.
- Icon picker for screens.
- Demo screen with sample widgets.
- Refreshed Settings window.

### Fixed

- Several widget layout glitches.

## [0.7.0] - 2026-04-11

Native Windows drag-and-drop and multi-monitor widget moves.

### Added

- Native Windows drag-and-drop for files, works with Explorer, VS Code and more.
- Drag widgets between monitors.
- Centralized account management.

### Fixed

- Edit mode dragging works again.
- Settings modal scrolls properly on smaller screens.
- Widgets no longer flash while refreshing data.

## [0.6.1] - 2026-04-07

Welcome widget and a richer File Explorer view.

### Added

- Welcome widget for new users.
- Richer File Explorer view.

### Fixed

- Gallery widget glitches.
- Multi-screen handling improvements.
- Update download issues.

## [0.6.0] - 2026-04-07

Improved multi-screen handling.

### Added

- Improved multi-screen handling.

## [0.5.3] - 2026-04-07

Demo mode in every widget.

### Added

- Demo mode shows sample data in every widget.

## [0.5.2] - 2026-04-05

New Gallery widget and more right-click actions.

### Added

- Gallery widget.
- More right-click actions across widgets.

## [0.5.1] - 2026-04-05

Auto-update download path fix.

### Fixed

- Auto-update download path corrected.

## [0.5.0] - 2026-04-05

Built-in auto-update support.

### Added

- Built-in auto-update support.

## [0.4.2] - 2026-04-05

License key verification.

### Added

- License key verification.

## [0.4.1] - 2026-04-05

Maintenance release.

## [0.4.0] - 2026-04-05

Maintenance release.

## [0.3.0] - 2026-04-05

Refreshed widget appearance.

### Added

- Refreshed widget appearance.
- Separate calculator widgets.

### Fixed

- GitHub Stats widget.

## [0.2.0] - 2026-04-05

More widgets, plus autostart and multi-instance fixes.

### Added

- More built-in widgets.
- Improved Git widget.

### Fixed

- Multiple instances bug.
- Autostart now works reliably on login.

## [0.1.0] - 2026-04-05

First public release.

### Added

- First public release: configurable desktop widget grid.
