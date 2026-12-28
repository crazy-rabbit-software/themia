# Google OAuth verification

Where the review of the Themia project (`themia-494012`) stands, what Google asked for last, and
everything its answer needs: the demo video's shot list, the reason for each scope and the reply.
Google accounts stay out of Add account until it passes (SPEC [S-3562]).

## Where it stands

| Date | What happened |
| --- | --- |
| 2026-04-23 | First video sent back: the consent screen did not show the scopes, and too little of the app was shown. |
| 2026-08-06 | The console said the app's name did not match the home page. The home page's headline now names Themia. |
| 2026-10-25 | Second video (https://youtu.be/cUbFyWuMdKw) put into Data Access, and a reply sent on the review thread. |
| 2026-10-27 | Sent back again. **This is the open request; it waits for our answer.** |

What the answer of 27 October asks for, for `gmail.readonly`, `calendar.events.readonly`,
`contacts.readonly` and `tasks`:

- [ ] A new video that shows **all** a user can do with each scope, and **why a narrower one is not enough**.
- [ ] **The source account beside the app.** For a read scope, the same messages, events and contacts in
      Google's own Gmail, Calendar and Contacts pages; for `tasks`, each change made in Themia showing up
      in Google Tasks. The second video lacked this for the read scopes.
- [ ] The consent screen with every scope unfolded and readable ("Show all services" if it is folded).
- [ ] The scopes the app asks for exactly those of Data Access (`OAuthClients.Google.Scope`).
- [ ] The publishing status stays "In production".
- [ ] A reply **on the same email thread** once the video is in Data Access.

Also needed, from the [verification requirements](https://support.google.com/cloud/answer/13464321) and
the [user data policy](https://developers.google.com/terms/api-services-user-data-policy):

- [ ] The privacy policy (https://themia.app/legal/privacy) says what Google data is accessed, used,
      stored, shared and deleted, and carries the Limited Use statement. The section is written
      (`themia.app`, `src/pages/legal/privacy.astro`, "Google user data"); it must be **live before the reply**.
- [ ] The consent screen's privacy link is that same address, and so is the home page's.
- [ ] The video is in English, shows the client ID in the browser's address bar, and is **Unlisted** on YouTube.

The project has a lifetime cap of 100 unverified users and stood at 96 on 2026-10-25. Record with an
account that has already signed in to Themia; a new one uses up a place.

## Gmail is the hard part

`gmail.readonly` is a **restricted** scope; the other three are not on Google's
[restricted list](https://support.google.com/cloud/answer/13464325). Restricted means a longer review and
[a yearly security assessment](https://developers.google.com/identity/protocols/oauth2/production-readiness/restricted-scope-verification)
for an app that can reach the data "from or through a third-party server". Themia has no server, but
Google's pages name no exemption for that: its reviewers decide.

Google can also fairly ask why `gmail.metadata` would not do. Themia fetches messages with
`format=metadata` (`MailWire.GmailMetadata`) and shows the sender, the subject, the time and Gmail's
snippet. Only the snippet, the message's first words, is body text. `gmail.metadata` is restricted too, so
moving to it would not make the review lighter.

The other way is to ask for calendar, contacts and tasks first and for Gmail in a later submission.
Until then Gmail is added as a mail server with an app password ([S-522]).

## Why each scope, and nothing narrower

For Data Access › the justification boxes, and for the reply.

- **`gmail.readonly`**: The Mail widget lists a folder's recent messages with their sender, subject, time,
  read state and first words, so a user can tell on the desktop whether a message needs opening.
  `gmail.metadata` gives headers and labels but not the message body, so it does not cover the first words. Themia
  never sends, changes or deletes mail and asks for no scope that could.
- **`calendar.events.readonly`**: The Calendar and Meeting widgets show the events of every calendar the
  user picks, including calendars shared with them. `calendar.events.owned.readonly` covers only calendars
  the user owns, `calendar.events.public.readonly` only public ones, and `calendar.events.freebusy` gives no
  titles, places or meeting links. Themia never changes an event.
- **`calendar.calendarlist.readonly`** (non-sensitive): Lists the user's calendars so they can choose
  which to show. The events scope cannot list them.
- **`contacts.readonly`**: The Contacts widget lists and searches the user's contacts with email addresses, phone
  numbers and companies, and the Calendar widget shows their birthdays. The People API's
  `connections.list` accepts only this scope and `contacts`, which could also write.
- **`tasks`**: In the Tasks widget the user adds, completes, renames and deletes tasks and renames a list, and Google
  Tasks gets each change. `tasks.readonly` allows none of that.

All of it goes from Google straight to the user's PC. Themia has no server that receives Google user data.

## Before recording

1. **Privacy policy**: live, with its Google section.
2. **Build**: from the current `winui`, with Google offered again **in that build only**: delete
   `GoogleProvider.Offered` (`src/Themia.Core/Accounts/HostProviders.cs`) in a separate worktree and do not
   commit it. The sign-in needs the client secret in `THEMIA_CLIENT_SECRETS` (`google=<secret>`), then
   `scripts/publish.ps1`.
3. **Account**: one with Gmail that is already counted, holding demo data only: six emails (two unread), two own calendars and one
   **shared by someone else**, events this week with a Meet link on one, contacts with a phone number, a company and
   a birthday this month, a task list with three tasks. Revoke Themia first at
   https://myaccount.google.com/connections, so the full consent screen appears.
4. **Screen**: Windows and the browser in English, notifications off, plain wallpaper, no other tabs. Have
   Gmail, Google Calendar, Google Contacts and Google Tasks signed in to the demo account in one window that fits **half
   the screen**, so app and source stand side by side. Only the primary screen is recorded.

## The shot list

The words in quotes are the captions added in the edit. Hold two seconds on every comparison.

1. **Title card**: "Themia: Google OAuth verification demo. Windows desktop app. OAuth client: Themia
   Desktop (187748979097-url067h00d18pjbjgskddssdj0nrq04s.apps.googleusercontent.com)", and the five scopes.
2. **The app** (10 s): the desktop with widgets. "Themia shows widgets on the Windows desktop. Google data
   goes from Google straight to this PC. There is no Themia server."
3. **Start the sign-in** (15 s): the edit bar's Accounts page, Add an account, Google.
4. **Google's sign-in** (15 s): the browser; choose the account; if the unverified notice shows, Advanced, Go to Themia.
5. **The client ID** (15 s): in the address bar, move along the URL until `client_id=187748979097-url067...`
   is readable, zoomed, for five seconds.
6. **The consent screen** (25 s): every scope on its own line, unfolded; scroll slowly, tick all, Continue.
7. **`gmail.readonly`** (60 s): the Mail widget beside Gmail in the browser. The same messages in the same order: point at sender,
   subject and **first words** in both. Send the account a new mail: it arrives in both. Read one in Gmail: it
   turns read in Themia. Switch the widget's folder to Sent. Search. Open a message from the widget: it opens in Gmail.
   Its right-click menu: Open, Reply and Copy, no delete. "The first words come from the message body,
   which gmail.metadata does not include. Read only."
8. **`calendar.calendarlist.readonly`, `calendar.events.readonly`** (60 s): the Calendar widget beside Google
   Calendar, same week. The widget's Calendars line lists the same calendars; tick the **shared** one, its events
   appear in both. Open an event's details. The Meeting widget shows the next meeting and its Join. "The shared
   calendar is not owned by this user, so calendar.events.owned.readonly would leave it out. Read only."
9. **`contacts.readonly`** (45 s): the Contacts widget beside Google Contacts: the same person with email, phone and company;
   search for a name. In the calendar turn on contact birthdays: that person's birthday, and the same date in Google
   Contacts. "contacts.readonly is the only read-only scope that lists a user's contacts."
10. **`tasks`** (75 s): the Tasks widget beside https://tasks.google.com. One change at a time, reloading Google's page after
    each: add a task, complete it, reopen it, rename it, delete it, rename the list. "Each change made in
    Themia appears in Google Tasks. tasks.readonly could not do this."
11. **Leaving** (15 s): sign the account out in Accounts: the widgets go empty. "Signing out removes the account and
    what was synced from it on this PC."
12. **End card**: "Themia, by Lometics GmbH. themia.app"

About six minutes.

## Recording, upload and reply

`scripts/demo-video.ps1 start` records the primary screen to `Videos\ThemiaDemo\raw-<time>.mkv`;
`scripts/demo-video.ps1 stop` ends it. The edit trims waits, adds cards and captions, and writes a
1080p MP4. Upload it to YouTube as **Unlisted**, not made for kids. Paste the link into Google Auth
Platform › Data Access › Demo video and the reasons above into the justification boxes, Save, then
reply on the review thread ("[Action Needed] OAuth Verification Request Acknowledgement"):

> Hello,
>
> Thank you for the review. We recorded a new demo video for project themia-494012: [video link]
>
> It shows the full consent screen with every requested scope, and then each scope in use next to the
> source account:
>
> - gmail.readonly ([time]): the Mail widget beside Gmail. It shows the first words of each message, which
>   gmail.metadata does not include.
> - calendar.events.readonly ([time]): the Calendar and Meeting widgets beside Google Calendar, including a
>   calendar shared with the user, which calendar.events.owned.readonly does not cover.
> - contacts.readonly ([time]): the Contacts widget and contact birthdays beside Google Contacts. It is the
>   only read-only scope that lists the user's contacts.
> - tasks ([time]): tasks added, completed, renamed and deleted in Themia, with each change shown in Google
>   Tasks. tasks.readonly cannot write.
>
> The app requests exactly the scopes configured in the Cloud Console. Themia is a Windows desktop app: the
> data goes from Google directly to the user's PC, and we run no server that receives it. Our privacy
> policy describes this under "Google user data": https://themia.app/legal/privacy
>
> Kind regards,
> Nathaniel Walser, Lometics GmbH

## Once it is approved

Delete `GoogleProvider.Offered`, name Google again where [S-3562] lists the texts, take Google out of the
listing's guard (`store/listing.test.mjs`) and put it into the listing, and package with
`THEMIA_CLIENT_SECRETS` set ([STORE.md](STORE.md)).
