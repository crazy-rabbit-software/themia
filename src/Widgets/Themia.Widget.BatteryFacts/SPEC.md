# Battery facts (BATTERY-FACTS)

The family project `Themia.Widget.BatteryFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): what the battery itself reports, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the sheet's rules, the SDK's `BatteryDetailRules` ([S-2423] the charge and status, [S-2424] the driver's structures, [S-2425] the times and health), and power events ([S-2509]).

Owning files: everything in this folder: `BatteryKinds.cs`, `BatteryFactRules.cs` (what each kind says, pure), `BatteryMetric.cs` (module and config
bases, the part over the hub's charge and battery pack feeds, the JSON context), `Preview/` (Debug renders, [S-22290]), `Localization/Locales/` (its own `BatteryFactsStr`). Tests:
`Tests/BatteryMetricTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself. The rows, causes
  and pictures named below are not drawn.
- **[S-11025]** *(Retired by [S-14660]: no card of picked facts.)*
- **[S-9800]** *(Retired: battery facts read the hub's charge and battery pack feeds, [S-14660].)*
- **[S-14660]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `batteryStatus` "Battery state", `batteryTime` "Battery time left", `batteryHealth` "Battery health", `batteryFullCapacity` "Battery capacity", `batteryDesignCapacity` "Battery when new", `batteryCycles` "Battery cycles", `batteryRate` "Battery drain", `batteryVoltage` "Battery voltage", `batteryTemperature` "Battery temperature", `batteryChemistry` "Battery type", `batteryManufacturer` "Battery maker", the family **Battery facts** under Devices &
  power (`AddFolderId.BatteryFacts`). A kind is called on the add page what its card calls itself.
- **[S-22282]** **What each says** is one record (`BatteryFactRules.Of`) of one read: the charge, the pack, the hour. A piece the battery does not give is
  left out. No figure: "--" and why, in this order: "Reading…" before the first read, "unavailable" where Windows does not answer, "No battery"
  ([S-1942]), then for a fact the pack withholds "Not reported" and the charge. A pack that counts in percentages of its own gives no watts and no
  watt-hours. Test `BatteryMetricTests.S22282_`.
- **[S-22283]** **The time left** says until when ("until 2:23 PM", from a day on with the weekday), the charge and the power drawn; its graph is the charge
  over the last hour, drawn smooth, and the straight dashed way to empty ([S-21460]), time running evenly over both. Whole hours are "1h" on a small card, never "1:00h". Charging it is "Battery full in", the way to full.
  Plugged in without charging it says "Plugged in 100%", or "Plugged in 80%" and "not charging", never "--"; on battery before Windows has an estimate
  "No estimate yet". An estimate over 48 hours is none. A low charge ([S-21968]) is a level only while the battery runs the PC. The state and the
  drain have the same graph; no other kind charts anything, and the hour is asked only while the card has room for it ([S-21971]);
  the graph keeps its place until it has come ([S-21977]). Its end is in words ("Empty at 2:23 PM") only on the state, whose lines do not say it.
  Tests `BatteryMetricTests.S22283_`.
- **[S-22284]** **The temperature** has its word under the figure and a scale from 10 to 65 °C with the two levels on it; without a sensor it says so. Test `BatteryMetricTests.S22284_`.
- **[S-22285]** **The state** is a word with the charge beside it ("On battery 78%", "Charging 40%", "Plugged in 100%") and the time left or to full under it; a card too
  small for both says the charge. Test `BatteryMetricTests.S22285_`.
- **[S-22286]** **The drain** is "Battery drain" or, while it charges, "Battery charging", its watts without a sign; plugged in and at rest it is 0 W, a reading. Test `BatteryMetricTests.S22286_`.
- **[S-22287]** **Health and capacity** are a share of what the battery held new: a rail with both ends in words, the capacity's figure "66.5 of 70.0 Wh". A
  battery over its design has lost nothing. Test `BatteryMetricTests.S22287_`.
- **[S-22288]** **Cycles, when new, voltage, type and maker** say their partner facts ("holds 66.5 of 70.0 Wh", "now holds 66.5 Wh", "at 78% charge", "made by SMP"). Test `BatteryMetricTests.S22288_`.
- **[S-22289]** Every kind is held to the shared check of the card's plan ([S-21974]) in every state, in English and German, and keeps the room of its widest
  values ([S-21976]): 100%, 9h 59m, the widest clock time, 88.8 W, 65 °C. Tests `BatteryMetricTests.S22289_`.
- **[S-22290]** Debug renders: `--state sample|started|charging|full|held|low|noestimate|worn|warm|hot|silent|waiting` beside `unavailable` (a family's own states, `SystemMetricPart.PreviewReads`).
- **[S-2023]** A click on the card ([S-2000]) opens Windows' Power & battery page (`ms-settings:batterysaver`); every kind declares it (`BatteryKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).
- **[S-14665]** **Battery charge** (`batteryCharge`) *(retired 2026-12-11)*: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The battery widget (`battery`) shows the
  charge; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.

Needs a manual pass: the cards on a laptop (charging, discharging, full) and on a desktop (each "--" and "No battery"; `--state unavailable` renders it anywhere).
