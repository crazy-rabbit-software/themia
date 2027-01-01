# Accounts and online widgets

Sign-in, sync, mail, tasks, calendars, weather, the web. How the tags work: [SPEC.md](../../SPEC.md).

## Where account data comes from

- **[S-89]** Mail, calendar, contacts and tasks are synced by Themia
  itself, from accounts it signs in to and stores on this PC ([S-500]..[S-539]). There is no external
  hub. The earlier design, which read them from a separate hub program ([S-90]..[S-99], [S-180]..[S-187]), is retired: a widget
  that depended on another program running and granting consent showed nothing whenever it was not,
  and the user wanted Themia to own its data. Nothing of that build's data is read ([S-1050]).
- **[S-3566]** **An account widget reads every account by default** (WR-107, owner 2026-12-17: "default for all the
  widgets like mail or contacts should be to show data from all the accounts"): a new Email, Calendar (every kind of
  the family), Meeting, Contacts or Contact names no account (its `AccountIds` empty, "every account
  offering its data", [S-541], [S-562], [S-580]), so it reads every signed-in account that feeds its category
  ([S-3565]), one signed in later too, until accounts are picked on its page (the Accounts block: All accounts
  on by default, [S-20030]). No way a widget is made names one: the gallery's drop and every Add widget make the kind's
  default config, and neither the first-run desktop nor a ready-made group carries an account in its fragment
  (`AccountWidgetDefaultsTests`). The Tasks widget too (owner, 2026-12-17, on the proposal: "Yes, as proposed"): with no
  account named it reads every task account, each one's default list (or the lists chosen of it) merged into one list sorted
  by due date with its list's name on each row, and a typed task goes to its page's "Add to" account (the first that
  takes tasks by default); one account and one list named keep that list's own order (the Tasks module's [S-18855]..[S-18859]).

## Web widgets: video stream

Ported from `widgets/online/video-stream` on `main`. The widget is a module of its own
(`src/Widgets/Themia.Widget.VideoStream`, its SPEC.md). Here: what it shares and the host's camera
connections it reads through `IWidgetHost.Streams`: `Services/Web/StreamSession.cs`
(`HostLauncherServices.cs`), `Themia.Core/Widgets/MjpegFrameReader.cs`, the SDK's
`VideoStreamRules`, `HlsVariants`, `RotatedBox` and `IWidgetContextActions`. The original's web element
widget is not part of this app ([S-1724]).

- [S-460]: retired 2026-12-23 by the module's [S-21346]: a stream without a name of its own is "Video stream", never its
  address, which is not drawn anywhere on the card.
- **[S-464]** A failed, dropped, stalled or ended stream says so (the module's [S-21346]) and
  retries after 2 s, 4 s, 8 s … capped at 30 s (`VideoStreamRules.RetryDelay`; was [S-05]/[S-06]). The
  counter resets on the first decoded frame and on any restart. The delay is armed by the failure and
  cancelled with the session. A stream that sends no bytes for 30 s counts as dropped — a socket
  deadline, which closes the original's [U-02] without a frame-rate watchdog.
- [S-465], [S-466], [S-467], [S-469]: moved with the Video stream widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.VideoStream/`).
- **[S-468]** Rotation 0/90/180/270, from settings (was [S-08]; the menu's Rotate is gone, [S-23694]). `RotatedBox` lays
  a sideways picture out against the swapped axes before turning it, so it fits instead of clipping.
  A value the enum does not name reads as none.
- **[S-1991]** Video stream: Space pauses and resumes (`ControlKeys.Stream`), as its buttons
  do, and is persisted the same way. Only a tile with a URL takes the keyboard.
- **[S-470]** `RefreshSeconds` 0–300, default 0 (was [S-17]). 0 holds the stream open at the camera's
  rate; any other value grabs one frame, closes the connection, waits, and grabs again — the only real
  throttle, since a camera pushes frames at its own rate. The cache-buster the original needed for the
  webview's memory cache is gone: `HttpClient` keeps no cache, and requests send
  `Cache-Control: no-cache` for any cache in between.
- **[S-471]** The reply's content type picks the transport (`VideoStreamRules.Classify`):
  `multipart/x-mixed-replace` → MJPEG, parsed here; `image/*` → a snapshot (live mode shows it once,
  interval mode polls it); `video/*` → Windows' `MediaPlayer`; an HLS playlist → `AdaptiveMediaSource`.
  Video is muted, looped, kept out of the system media flyout, and the player is created only for such
  a stream. Anything else — an HTML login page, a 401/403/404 — is "not a camera stream" and is **not**
  retried on a timer.
- **[S-472]** MJPEG frames come out of `MjpegFrameReader`: a part's `Content-Length` is trusted when
  present (a JPEG can contain the boundary bytes), otherwise the part runs to the next delimiter;
  quoted and `--`-prefixed boundaries, LF-only line ends, preambles, header-less parts and keep-alive
  empty parts are handled; with no boundary at all, frames are cut at the JPEG start/end markers. A
  frame past 8 MB, or a stream that never delimits, overflows and is reconnected rather than buffered.
  Frames are decoded by WIC at the size drawn; while one decodes, newer frames are dropped, not queued.
Not ported, on purpose: the `demoVideoFrame` demo fixture. The video stream stays
unguarded, as in the original. RTSP stays unsupported ([U-01]);
credentials in the address are refused ([U-03]).

## Accounts and sign-in

Themia's own accounts, the source of mail, calendar, contacts and tasks. Ported from the classic app's `widgets/office/email/src/lib.rs`
(storage, DPAPI, the four OAuth flows, IMAP/DAV verification, retry) and its Email SPEC [S-45],
[S-47], [S-51], [S-53]; code in `src/Themia.Core/Accounts/` (pure) and
`src/Themia.App/Services/Accounts/`; what the user sees of them is ⚙ › Accounts (SETTINGS-ACCOUNTS).

- **[S-500]** A closed set of providers, the provider modules compiled in ([S-6910]): Microsoft,
  Google, IMAP, CalDAV, CardDAV (`HostProviders`, declared in Core). A provider this build does not
  know is dropped on load and reported, never carried as a string ([S-1901]). A held-back provider
  (Google today, [S-3562]) is still one of them: its accounts load as any other's.
- **[S-501]** Providers are written under lower-case names (as the original wrote them), so the
  file stays readable and a hand edit is easy to validate. The name is the provider's module id
  (`microsoft`, `google`, `imap`, `caldav`, `carddav`); it is read forgiving case and surrounding
  space, as it always was.
- **[S-502]** What an account feeds (a `FeatureSet` of `FeatureId`s: `mail`, `calendar`, `contacts`,
  `tasks`, `HostFeatures`) and how it proves itself (`AccountAuth`) follow from the provider's module
  alone. Widgets ask for a feature, never a provider name.
- **[S-622]** A CalDAV account (any server: Nextcloud, iCloud, Radicale, a DAVx⁵ / jtx Board setup)
  feeds `calendar` and `tasks` (`CalDavProvider`, issue 185): its calendar home set's VEVENT
  collections are calendars ([S-567]) and its VTODO collections task lists ([S-618]), read-only
  ([S-621]). Nothing new is asked at sign-in; the one stored collection and password serve both.
- **[S-503]** `accounts.json` lives beside `state.json` and carries a `schemaVersion`; a newer schema is
  set aside rather than half-read.
- **[S-504]** Every stored entry becomes a whole `Account` or nothing. A field that says *where* the
  account is (provider, IMAP host, DAV address) cannot be guessed and its entry is dropped; a field it
  can live without (nickname, IMAP port) is repaired; a missing secret is kept as "sign in again".
  Every drop and repair is logged. Duplicates keep the first.
- **[S-505]** Ids are built as the classic app built them, DAV aside (`google:<sub>`, `imap:user@host`,
  `caldav:user@authority/path` of the collection, the Graph id for Microsoft), so signing in again
  replaces the account (keeping its nickname), while a second collection of the same user on the
  same server (Google's per-calendar CalDAV addresses) is a second account (classic #133).
- **[S-506]** A secret is stored as `dpapi:v1:` + base64 of a DPAPI blob — the classic envelope byte
  for byte. Untagged text and a damaged payload are told apart from a good blob.
- **[S-507]** An access token within five minutes of expiry is treated as expired; a missing or absurd
  `expires_in` becomes an hour (ceiling 30 days).
- **[S-508]** PKCE S256 (RFC 7636 test vector pinned) with a 43-character unreserved verifier, and a
  random state compared in fixed time.
- **[S-509]** Microsoft signs in against `common` with the classic client id and the scopes the
  widgets need (`User.Read Mail.ReadWrite Calendars.Read Contacts.Read Tasks.ReadWrite
  offline_access`; no file scope, [S-1901]), by the browser flow of [S-1780] (was: device code);
  Google's consent URL asks for `access_type=offline` and `prompt=consent` so a refresh token always
  comes back.
- **[S-513]** The loopback redirect is read from the request line; the state is checked before anything
  else is believed (error included); malformed pairs are skipped; a request that is not a redirect
  (favicon) is answered 404 and the listener keeps waiting.
- **[S-515]** DAV multistatus is read by local name (any prefix), properties under a non-2xx propstat
  are absent, a body that is not XML reads as nothing, DTDs are refused.
- **[S-516]** DAV hrefs resolve against the URL the answer came from after redirects; the `.well-known`
  address sits on the origin; a bare host typed by the user becomes https.
- **[S-517]** Adding a CalDAV/CardDAV account discovers the collection (RFC 6764): the typed URL, then
  `.well-known`; a collection is used verbatim, otherwise principal → home set → first usable
  collection (a calendar advertising components must include VEVENT). Credential failure on every
  candidate is reported as such; "signed in but nothing there" wins over a 404 from the fallback.
- **[S-518]** A throttle (a 429, or a 403 or 503 naming a `Retry-After`) is never waited out inside the
  request: the answer comes back at once as `RateLimited` carrying `RetryAt` (the `Retry-After`, seconds or an
  HTTP date, at most two hours; a 429 naming none waits a minute; `RateLimitRules.PlainThrottle`), a token renewal's
  too, and the item's schedule waits for it ([S-2609], [S-9901]). Nothing is retried in the request, so a refresh
  never hangs for minutes on a busy server.
- **[S-519]** Redirects are followed by hand (the framework drops `Authorization` and rewrites
  PROPFIND): never to a non-http scheme, never https→http, never from a public host to a loopback or
  private address. A bearer token only follows to the same origin; a DAV password may follow an
  https→https hop to another host (iCloud shards). A paging link is only followed on the first page's
  own https origin.
- **[S-520]** Failures are a typed `AccountException` (`AccountError`), carrying the provider's own
  words when its body has any of the known error shapes, and mapping onto the widget `FetchStatus`.
- **[S-521]** IMAP login uses quoted strings, or literals for values a quoted string cannot carry, and
  recognises greetings and tagged answers.
- **[S-522]** Typing an address fills the IMAP server (or DAV address) from a small provider table —
  exact domain or subdomain only, only into fields the user has not typed in, no Outlook.com entry.
- **[S-524]** `accounts.json` is written atomically (temp + move) by one writer. A corrupt file is
  moved aside, never deleted; a file that exists but cannot be read makes the store read-only for the
  session so it is never overwritten with an empty list.
- **[S-525]** Secrets are sealed with DPAPI for the current Windows user (`CryptProtectData` via
  `[LibraryImport]`, output wiped and `LocalFree`d on every path). Sealing never falls back to plain
  text. A secret that will not open is reported on the account ("sign in again"), never dropped.
- **[S-526]** One HTTP client for every account request (pooled, user agent, 10 s connect, 30 s per
  request, 16 MB read cap) and one path through it.
- **[S-527]** The browser sign-ins (Google, Microsoft) come back to a raw listener on a random loopback
  port, answering one request; the browser wait gives up after five minutes ("did not come back within
  five minutes. Start again."). Google's redirect names `http://127.0.0.1:<port>`.
- **[S-528]** An IMAP account is saved only after a TLS connect, greeting and LOGIN succeed (then
  LOGOUT); nothing is selected or read. The check is the mail sync's own session with no job
  (`ImapMailClient.VerifyAsync`, the ID of [S-553] included), judged by the one verdict both share (`ImapVerdict`: a BYE
  greeting is the server's trouble, an offline PC is offline, only a LOGIN refused for its credentials asks for a sign-in;
  `ImapVerdictTests`); sign-in had a client of its own that judged the same server differently (audit 2026-11-20, ordered
  by the owner: "actually do all of them one after the other. be thorough").
- **[S-529]** `AccountService` (one, in `AppServices.Accounts`) lists, renames, signs out and adds;
  `AccountsChanged` is raised on the UI thread. A user action whose save fails changes nothing.
- **[S-530]** Token refresh is single-flight per account; whoever waited re-reads the account and uses
  a token another caller already fetched. Only the token fields of the account as it is *now* are
  written, and an account signed out mid-refresh is not resurrected. A revoked grant marks the account
  "sign in again"; nothing ever deletes it.
- **[S-531]** Every authorized request gets its provider's proof; a 401 on an OAuth account triggers
  exactly one refresh and one retry.
- **[S-532]** List helpers follow Graph `@odata.nextLink` and Google `nextPageToken`, item by item
  through a source-generated contract, up to a caller's maximum and 50 pages.
- **[S-533]** DAV requests go as the account with basic auth, `Depth`, and the method and body kept
  across redirects.
- **[S-534]** IMAP credentials are opened only when a session asks for them.
- **[S-535]** OAuth sign-ins verify who signed in (Graph `/me`, Google userinfo) before saving.
- **[S-536]** Google's Desktop client secret is never in source: it is compiled in from
  `THEMIA_CLIENT_SECRETS` under Google's key (`google=…`, [S-9917]; a generated constant, the whole
  value checked by the build); without it, Google sign-in refuses before the browser opens and token
  refresh fails with the same sentence. Any provider whose browser member needs a secret behaves the
  same way.
- **[S-3820]** What an account has on this PC is counted from the shelf a sync service just loaded or
  saved (`SyncStats.Of`: mail messages over folders, calendar events over windows (birthdays aside),
  contacts, tasks over lists; the newest successful read; the queued changes), never by opening a
  file for it.
- **[S-3823]** `SyncHost.Ledger` holds every shelf's latest numbers this run (`SyncLedger`, per owner
  and kind, thread-safe); `SyncHost.Report` raises `StatsChanged` on the UI thread when they change,
  and ⚙ › Accounts follows them while it is open ([S-3559]). A sign-out purges the shelves and forgets the numbers.
  A kind whose service has not loaded its shelf this run (no widget reads it) shows nothing yet.
- **[S-1901]** No GitHub or Claude account and no OneDrive access: they went with the widgets that
  used them ([S-1902]), with the GitHub device-code and token sign-ins, Claude's paste-back sign-in
  and Microsoft's `Files.Read` scope. A stored `github` or `claude` entry in `accounts.json` is an
  unknown provider: dropped on load and reported ([S-500]).
- **[S-1780]** Microsoft signs in with the authorization-code grant + PKCE (S256) in the system
  browser: `…/common/oauth2/v2.0/authorize` with `response_type=code`, `response_mode=query`,
  `prompt=select_account`, a fresh state and challenge, and redirect `http://localhost:<port>/`; the
  code is exchanged at `…/token` with the verifier, the same redirect URI and the scopes, and no client
  secret (a public client). Microsoft and Google run this as one path, each provider's browser
  member ([S-9910]); they differ only in the member's data: addresses, Google's secret ([S-536]),
  the extras on the sign-in page and the "who" call ([S-9916]). The app registration must list `http://localhost`
  under "Mobile and desktop applications" (Microsoft ignores the port of a localhost redirect, but does
  not match `127.0.0.1` against it).
- **[S-1781]** Microsoft's callback is validated by the same reader as Google's ([S-513]): a wrong or
  missing state is refused before anything else is believed; `error` ends the sign-in with its
  `error_description` (`access_denied` reads "cancelled"); a missing or empty `code` is an error, never
  a sign-in. Codes, states and tokens are never logged ([S-983]).
- **[S-1782]** A token exchange answer is a grant only when it is a 2xx with a non-empty string
  `access_token`; `expires_in` is read as a number or numeric string; anything else fails with the
  provider's `error_description` cut to its first line (Microsoft appends trace ids), else its
  `error`, else the HTTP status. Microsoft and Google exchanges share it.
- **[S-1784]** The loopback listens on 127.0.0.1 and, on the same port, on ::1, so a `localhost`
  redirect lands whichever address the browser tries first; without ::1 (IPv6 off, port taken there)
  it carries on with 127.0.0.1 alone, which browsers fall back to.
- **[S-19500]** The page the browser is left on after a sign-in (owner 2026-12-14: "should look nicer.
  right now it is just the text basically") is a card on Themia's amber glow: Themia's mark with a
  green tick (signed in) or a red mark of warning (not completed), THEMIA, the heading and the line of
  [S-527]. One page, no script, nothing fetched (the mark is inline SVG); light or dark after the
  browser's scheme; right to left in Arabic, Urdu and Persian; heading and line HTML-encoded
  (`SignInPage.Html`).
- **[S-19501]** The loopback reads the browser's whole request (its head to the empty line, 64 KB at
  most) before it answers, then ends its sending side and lets the browser close first, waiting two
  seconds at most and dropping what still arrives (`LoopbackHttp`). Closed with the request's headers
  unread, the connection is reset by Windows and the browser throws the page away: it showed "This
  site can't be reached" for a sign-in that had gone through and been saved (owner, 2026-12-17: "i
  cannot log in with my microsoft account", "it just shows a site cant be reached page").

Not ported: the anonymous endpoint probe and its preset health badges ([S-46], [S-48]) — the presets
here are a fill-in table and the add itself is the check; the two-page preset picker and brand icons
([S-47]) — one form with auto-fill instead; STARTTLS on port 143 — the classic app spoke implicit TLS
only; RSS "accounts" — feeds are a widget setting here; the `devOnly` gate on Google OAuth — a
release decision, not wired. Digest auth for DAV is not supported (basic only, as before).

## Mail

The Mail widget reads Themia's own accounts ([S-529]) — Microsoft (Graph), Google (Gmail) and IMAP —
instead of a separate hub program; [S-90]/[S-91] no longer describe it. Ported from the classic app's
`widgets/office/email` (its SPEC tags in brackets) and the mail half of its `lib.rs`.

- **[S-545]** Graph `mailFolders/{f}/messages` (`$top`, `$select`, newest first); Gmail `messages`
  list then `format=metadata` per message, four at a time, the snippet's entities decoded, web link
  `?authuser=<address>#all/<thread>`; IMAP per [S-553]. One message shape for all three, carrying
  the account, provider, folder and the provider's own id.
- **[S-546]** One `MailService` per app (`AppServices.Mail`). Widgets open shared feeds keyed by
  accounts + folder + count, which are views over the stored folders ([S-2620]): opening one draws
  what is stored and asks nothing. Each folder a Mail widget in any view reads has its counts probed
  every 2 minutes (Graph folder, Gmail label, IMAP `STATUS`) and its list fetched only when they move
  or every 15 minutes [S-25, S-26]; Refresh fetches now. Failures back off on `Backoff` (429 far
  longer); a state change is logged once. The cadence rides the shared ticker, so it stops while the
  desktop is hidden, and ends when no widget in any view reads mail ([S-2608]).
- **[S-547]** Open: a Microsoft message deep-links to `ms-outlook://emails/<id>` when Outlook's
  protocol is registered, else its Graph web link; Gmail opens its thread, read over IMAP too ([S-24840]); any other IMAP opens in the mail app that finds it ([S-24872]), else has no web view and
  opening is a logged no-op with the reason on the header [S-30]. Reply: Outlook's reply link, else
  `mailto:` with `Re:` [S-31]. Only those link shapes reach the shell, through
  `ShellLauncher.OpenMailLink` and `MailLinks.IsLaunchable`.
- **[S-548]** The merged list is the newest N across accounts (undated last); times read now / 5m /
  3h / 2d / Sep 20 in list and compact, a time today / weekday / date in the row view [S-09], and
  re-label every minute without a fetch.
- **[S-549]** Screens are the kit's ([S-7040], [S-6421]): no mail account (the Set up button,
  [S-1862]), chosen accounts gone, every account needing a sign-in (naming it), each with the
  Accounts link; loading; with nothing held each failed account's line ("Work: No network");
  an empty folder ("No messages in Junk", no full stop after a single sentence); a list whose failed or signed-out accounts are the
  header's problem lines [S-04, S-05, S-06]. Mail's own failure sentences went with `MailScreens.Decide`.
- **[S-550]** IMAP headers: folded fields unfold, the blank line ends the block, RFC 2047 words
  decode with their own charset (the word ends at the `?=` after the encoding, so a Q word starting
  `=C3` is one word), From splits name and address (including `addr (Name)`).
- **[S-551]** Dates apply their zone to a true instant [#45(d)]; the US zone names RFC 5322 defines are
  honoured (the classic app kept EST as wall time) and any other name reads as UTC; two-digit years
  are 19xx/20xx; an unparseable date is null, never a guess.
- **[S-552]** The IMAP preview walks MIME [S-52]: first text/plain, else text/html, attachments and
  non-text skipped, quoted-printable / base64 / charset decoded before the whitespace collapse, 200
  characters, bounded (6 levels, 32 parts, 16 KB a part). The body stays bytes (Latin-1 chars) until
  a part's charset decodes it, so 8-bit ISO-8859-1 bodies survive; the legacy code pages (KOI8-R,
  windows-1251, GBK, Big5, Shift_JIS; classic #147) are read from the in-box tables, in bodies and in
  RFC 2047 words. A seven-bit charset that is not ASCII (ISO-2022-JP, ISO-2022-KR, HZ) goes by its label before
  the UTF-8 reading, which its bytes would pass too; with no charset or a plain ASCII one, and in a raw header,
  ISO-2022-JP's own escapes name it; a byte above 0x7F under such a label is read as if unlabelled (issue 212).
  A cut at the 16 KB bound inside a character never throws (classic #164). HTML block
  tags leave a space.
- **[S-553]** IMAP over implicit TLS, one session per job: LOGIN (literal when a value needs one), then
  the RFC 2971 `ID` (name and vendor only) when the server advertises it (163.com refuses SELECT
  otherwise, classic #169),
  LIST once for folder resolution, `EXAMINE` (read-only) and
  `FETCH n:m (UID FLAGS RFC822.HEADER BODY.PEEK[TEXT]<0.32768>)` — parenthesised [S-38/#45], never
  setting `\Seen`, and capped at 32 KB of text per message. Responses are framed by their literal
  lengths and parsed in Core. A refused LOGIN marks the account "sign in again" unless the server
  says `[UNAVAILABLE]` / `[INUSE]` / `[LIMIT]`.
- **[S-24840]** **Gmail read over IMAP opens its messages** (issue 219): on Gmail's server (`ImapRules.IsGmail`), whatever the
  address's domain, a message's page is Gmail's search for its `Message-ID` (`rfc822msgid:`), for the name the account signs in
  with: Gmail shows that one message. The header is fetched with the rest, nothing more is asked. Messages stored without
  a page are read once more in full. Tests `MailImapTests.S24840_`. **Needs a live check**: a Gmail account by app password.
- **[S-24872]** **Other IMAP messages open in the mail app** (issue 45, a Thunderbird user: "the open option still doesn't work"): the message's `mid:` link
  (RFC 2392, its `Message-ID` without brackets, percent-encoded), where a program has registered the scheme; Thunderbird does, and looks in all its
  accounts. Registered by none: the word that there is no page, as before. Tests `MailImapTests.S24872_`. **Needs a live check**: with Thunderbird installed.
- **[S-554]** Folder resolution: INBOX; else the SPECIAL-USE mailbox (RFC 6154, not `\Noselect`);
  else the first candidate name present (Gmail's `[Gmail]/…`, Outlook's `Sent Items`, `INBOX.Sent`);
  else the first candidate.
- **[S-555]** IMAP handles are `folder|uid|uidvalidity` (`folder|uid` when the server reported no
  validity); a bare `uid` or anything else is refused.
  Every change SELECTs the listed folder and refuses on a known UIDVALIDITY mismatch.
- **[S-556]** Fitting the tile: the account tag needs 260px, the preview 120px of height (one line
  under 240px), the time 110px; the row view keeps the most
  essential columns whose minimums fit (From, Subject, Date, Account, Preview — so a narrow tile keeps
  From and Date), in the user's order, never fewer than one; the column header needs 140px.
- **[S-558]** Write email (issue #6): the card menu offers it under Refresh, once per account the widget reads ("Write
  email from Work" when there are several), whatever the screen. It opens a new message where the account lives
  (`MailLinks.Compose`): Microsoft Outlook on the web's compose page — outlook.live.com for a personal account (Graph's
  web links say so; before any message is held, an Outlook.com / Hotmail / Live / MSN address), else
  outlook.office.com; Gmail `mail.google.com/mail/?authuser=<address>&view=cm&fs=1`; IMAP a bare `mailto:` for the
  default mail app. A bare `mailto:` is the fourth launchable shape ([S-547]); a refusal from the shell is a line of
  the header's problem glyph ([S-7064]).
- **[S-559]** When mail last refreshed (issue #120): the menu's Refresh names the list's age, "Refresh ·
  updated 3 min. ago" (the language's short relative time, "now" under a minute or for a clock
  ahead), of the oldest account in the feed. "Updated" is when a list was last known current: fetched,
  or a probe found its counts unchanged ([S-546]); the failure stamp of [S-2612] uses the same time.
  Nothing new on the tile: the rows already carry their own times ([S-666]).

Not ported, deliberately: the per-widget header hide and label [S-03, S-19] (the card's own header
placement and label do this for every widget), the "unread only" filter, and the composite
`account:id` message ids (the account travels separately). Keyboard navigation, the header sort
button, the scroll fade and the envelope icons are ported in [S-1281]..[S-1289].

## Tasks

Ported from `widgets/office/todo` on `main` and its Graph / Google
calls in `widgets/office/email/src/lib.rs`, off the earlier hub program and onto Themia's own accounts. Owning
files: `Themia.Core/Tasks/*` (wire, Today fan-out, local store), the SDK's `Tasks/*` (model, due
dates, list rules, optimistic edits, the lists on this PC, the `IWidgetHost.Tasks` contract, the
ladder and its keys), `Themia.App/Services/Tasks/*` (the service). The widget is the module
`src/Widgets/Themia.Widget.Tasks` (its `SPEC.md`: the list picker, the styles, load repair, the
important mark). Tests: `TaskRulesTests`, `LocalTaskListsTests`, `TaskSyncTests`.

- **[S-590]** A Tasks widget reads Microsoft To Do (Graph), Google Tasks or a CalDAV server's task
  lists ([S-618], read-only) through an account with the Tasks feature, or a list kept on this PC (`TaskSource`, a closed set). No account
  named means every such account and no list named each one's default list, merged ([S-3566], the Tasks module's
  [S-18855]), so a widget dropped by a signed-in user shows tasks without a trip to settings; a *named* account that has gone is never
  swapped for another — the widget says so. Every non-list state names itself (no account, sign in
  again, account gone, no lists, loading, offline / provider error, no list on this PC) and the ones
  ⚙ › Accounts can mend link there; a list on this PC needs no account at all.
- **[S-591]** One `TaskService` per app (`AppServices.Tasks`). Widgets on the same account share its
  stored tasks and one sync ([S-2650]); a widget's own tick asks nothing. A sync never stacks on one
  still out (a forced one is remembered and runs after); failures back off through `Backoff` (a 429
  far longer). Graph and Google are
  read through `GetGraphPagesAsync` / `GetGooglePagesAsync` (400 tasks a list at most); ids are
  escaped into the path; completed tasks are filtered for Graph here and by Google's own
  `showCompleted`; Google's hidden and deleted tasks are dropped; every Graph status but `completed`
  is open work. Refresh is configurable, 30–600 s (default 60 s).
- **[S-593]** A due date is a calendar day: midnight of the intended day (Graph zoneless, Google UTC
  `Z`, a bare date, or midnight at any offset) is read verbatim; anything else is an instant —
  zoneless is UTC — resolved to the viewer's local day (the To Do mobile encoding, classic #101).
- **[S-594]** Labels: Overdue / Today / Tomorrow / short weekday (2–6 days) / `14 Oct`, counted in day
  numbers so a DST change cannot shift them. Overdue is said in words and in the critical colour, and
  never for a finished task.
- **[S-595]** Completed tasks are hidden unless "Show completed" is on; then they are struck through
  (under Today only those finished today, [S-612]). Completing one with completed hidden makes it
  leave the list at once (no timed removal). This and the filters of [S-611] are one rule
  (`TaskRules.Visible` over a `TaskFilter`).
- **[S-596]** Today (`__today__`, the classic id) is every task due today or overdue across the
  account's lists (at most 50, read one at a time), oldest first, stable within a day; undated tasks
  are not in it. A failing list is skipped and logged; when every list fails the first error is shown
  rather than "nothing due". A task added from Today is created due today in the default (else first)
  list.
- **[S-597]** Completing, reopening, renaming and deleting are optimistic (`TaskEdits`): the change
  shows at once and a refusal takes it back (a deleted task returns to its place), with a warning in
  the header saying why. A confirmed change stays on top of any refresh that started before it was
  confirmed, so a racing poll cannot flash the old state; a change still in flight always stays.
  Writes to one account go out one at a time, in order, through its persisted queue ([S-2653]):
  offline or throttled a change stays on screen and waits; only a refusal takes it back. Every feed
  of the account (a list and Today) shows the same pending changes. The round marker is the one control that completes a task.
- **[S-598]** Neither provider stores a hand-made order, so an account list's order is task ids in the
  widget's config (`ApplyOrder`: known ids first, unknown ones — new tasks — after, or before with
  [S-610]; a gone id leaves no hole, a duplicate cannot double a row). A list on this PC is its own
  order. A move is written over the whole list (`MergeOrder`), so tasks hidden by "Show completed" or
  a filter ([S-611]) keep their slots. Rows move by dragging ([S-786]) or with Alt+Shift+Up / Down on the
  focused row ([S-3802]); the row's menu has no Move up / Move down.
- **[S-599]** A new task is added from the add footer pinned at the bottom of the widget ([S-3850]; Enter adds and keeps the box
  open for the next; leaving it adds and closes) and appears at the bottom (the top with [S-610]):
  optimistically under a temporary id that is never written to, then under the provider's id, with
  the whole list's order pinned into the config (`PlaceAdded`) so the next refresh cannot re-sort it.
- **[S-600]** Double-click a task (or Rename in its menu) to rename it in place. Enter or leaving the
  box commits, Escape cancels, a blank or unchanged title writes nothing. The request is a PATCH of
  the title alone, its body written with a JSON writer so a quote cannot break out.
- **[S-601]** A title is one line, cut with an ellipsis; the tooltip carries the whole title, its
  state, due date and priority. The "Title lines" setting is retired (G2, 2026-10-29): a row's
  height is its lines' ([S-6712]), never its title's.
- **[S-603]** Lists on this PC are one pool in `tasks.json` beside the state (`schemaVersion` 1),
  shared by every widget: renaming a list retitles each widget showing it, and deleting a widget keeps
  its tasks. Load validates every entry (a list needs a non-empty id and a name, a task an id and a
  title; a repeated id keeps the first; a non-boolean `done` is false). Absent is a quiet empty pool;
  unparseable or newer is moved aside and reported; unreadable makes the pool read-only for the
  session. Saves are atomic, single-writer and coalesced, and flushed at exit.
- **[S-604]** The widget's settings: the source box (every account, each account, This PC); for an
  account the list box; for This PC the pool itself — pick a list, rename it as you type (a blank name
  is kept so the box can be cleared), add one (`New list`, `New list 2`…), delete one after a
  confirmation that names its task count. Switching to This PC lands on the list it had, else the
  first, else a new one — only the last creates anything. A deleted list leaves its widgets on "Pick
  or start a list", never on another list's tasks.
- **[S-610]** "New tasks at the top" (per widget, settings, off by default = [S-599]): a task added
  here goes first — a list on this PC inserts it at the head of its array; an account list pins it
  first in the widget's order — and tasks the widget's order has not seen (added on a phone, or a
  temporary row confirmed under the provider's id) lead the list instead of trailing it. Neither
  provider is asked to move anything: Graph keeps no order and Google's `position` is not read
  ([S-598]); the order stays the widget's own.
- **[S-611]** Filters (per widget, in settings under Filter; none by default): Due — any time,
  overdue (open tasks only: a finished task is never overdue, [S-594]), today, this week (the
  calendar week holding today, from the regional week start [S-564]), no due date; Important only
  (To Do's importance); Title contains (words, any case, at most 100 characters, written on Enter or
  leaving the box). Due and importance exist only on account tasks: a list on this PC applies the
  text filter alone and its settings do not offer the others. Filters combine with "Show completed"
  and Today. A list a filter empties says "No tasks match the filter."; while a filter narrows the
  list the add footer hides ([S-3850]), because a task typed there could vanish as it is added.
- **[S-612]** A finished task carries when it was finished (`TaskStamp`, parsed at the boundary from
  Graph `completedDateTime` — To Do may write the day only, midnight, which reads as that day — or
  Google `completed`; a value that is not a date, or one on an open task, is none). Under Today,
  "Show completed" shows only the tasks finished today in the viewer's zone, as To Do's My Day does
  (#137); a list shows every finished task. A tick shows its own moment until the provider's arrives,
  a reopen clears it. Stored in the task shelf ([S-2651]); a list on this PC has no Today and keeps none.
- **[S-613]** My Day (#128, #137): Microsoft Graph does not expose it — no `todoTask` property
  (v1.0 or beta) says a task is in My Day and no `wellknownListName` names it (checked 2026-10) —
  and Google Tasks has no such list. So Today ([S-596]) stays what can be read honestly: every task
  due today or overdue, across the account's lists, with today's finished ones ([S-612]). It is
  called "Today", never "My Day".
- **[S-618]** CalDAV task lists (issue 185): the account's calendar home set (found as for calendars,
  `DavHomes`: the stored collection, its home set directly or through the principal, never on another
  origin, [S-578]) is listed at Depth 1 and every collection whose
  `supported-calendar-component-set` includes VTODO is a list (`DavOffice.TaskLists`; one that
  advertises no set takes every component, RFC 4791 §5.2.3); a VEVENT-only calendar and the
  scheduling inbox are not. The stored collection is the default list when it takes tasks, else the
  first. With no home set to list, the stored collection is the one list. The lists are the same
  chooser as every account's ([S-592], [S-7516]), Today included ([S-596]).
- **[S-619]** A list is read whole with a `calendar-query` REPORT for its VTODOs (`DavOffice.TodoQuery`,
  no time range, no expand, finished ones included and filtered here, [S-595]) on the account's sync
  and cadence ([S-591], [S-2652]: single-flight, backed off, failures in the one vocabulary,
  [S-615] its stale rule), no change cursor. `IcsTasks` reads each VTODO: SUMMARY (unescaped,
  unfolded), DUE (a DATE or a wall-clock midnight, floating or zoned, is the day; any other time is
  the instant it names through the object's VTIMEZONE, [S-578], [S-593]), done when STATUS is
  COMPLETED or, with no STATUS, when COMPLETED is set or PERCENT-COMPLETE is 100 (COMPLETED its
  stamp, [S-612]), important for PRIORITY 1 to 4 ("Important only" is offered, [S-6070]). A
  CANCELLED task is no row; one without a UID is skipped (no id survives a refresh); a UID seen twice
  is one task. The task model is flat and has no categories: RELATED-TO subtasks are rows like any
  other, CATEGORIES are not read. VEVENTs and VJOURNALs in the same collection are not tasks.
- **[S-620]** A recurring VTODO (RRULE over DUE, else DTSTART; EXDATE; RECURRENCE-ID overrides) is one
  row under its UID: its current instance, the first occurrence due today or later that an override
  has not finished or cancelled (earlier ones count as done), with a moved instance's own fields;
  once the rule has run out, its last occurrence; a finished master is the finished task. An
  unsupported rule ([S-576]) shows the master once. Picked at each sync against the viewer's day.
- **[S-621]** CalDAV tasks are read-only, by decision (issue 185): writing a VTODO back is an
  If-Match PUT of the whole object other clients wrote. The task account says so
  (`TaskAccount.ReadOnly`, `ITaskFeed.ReadOnly`, `TaskWire.ReadOnly`): no tick (the check does
  nothing; its tooltip and the row menu's one disabled line say "Read-only here: change it in the app
  it syncs with"), no Rename or Delete, no add row, no Rename list…, and the properties menu says
  why under the list line ("Tasks from <account> are read-only here…"). The week planner's ring
  does nothing and says so. The service queues no write for the account and the remote refuses one
  (`AccountError.Refused`) as the floor under it. A widget's own row order ([S-598]) still moves:
  it is the widget's config, not the server's.

Not ported, deliberately: the pop-out window [S-39] (out of scope by user decision), the per-widget
header hide and label [S-02, S-20] (the card's own header does this for every widget), the 600 ms delay before a completed task leaves the list [S-26] (no wall-clock timing in the
list; it leaves at once), the one-shot `localTasks` config-bag migration [S-59] (no release
of this app wrote that shape, [S-1050]), and the single click on a title that renames with the caret at
the click point [S-50] (a click focuses the row for the keyboard; double-click or F2 renames).
Drag-to-reorder, keyboard navigation, Tab between editors, the scroll fade and the "!" badge are
ported in [S-781]..[S-788].

## Calendar and contacts

The Contacts widget is the module `contacts` (`src/Widgets/Themia.Widget.Contacts/`, its `SPEC.md`:
the view's search box, the details avatar and the page's count box); the people, their rules and
the shared source stay here under their tags.

The classic Calendar and Contacts widgets, on Themia's own accounts ([S-529]) instead of the earlier hub
hub. Pure rules in `Themia.Core/Office` (tested), one shared source in `Services/Office`, the views in
`CalendarView*.cs` / `ContactsView.cs`, options in the SDK's `OfficeMenuLines` (the properties menu, [S-3719]).

- **[S-560]** Calendar shows events from Microsoft Graph (`calendarView`, `Prefer:
  outlook.timezone="UTC"`), Google Calendar (`events`, `singleEvents=true`) and CalDAV (`REPORT
  calendar-query`) accounts. An all-day event is held as two dates (first day, exclusive end) and is
  never converted between zones; a timed one as two instants. Clicking an event opens its provider
  page (CalDAV has none: tooltip only).
- **[S-561]** Config, one for every calendar style ([S-3601], [S-3641]): `accountIds`, `calendars`,
  `calendarColors`, `showBirthdays` (on); the week style adds `weekFrom` ([S-3637]; its days are the card's), the agenda
  `agendaCount` (1–100, 20) and `agendaDays` ([S-3636]). No `layout`: the style is the layout
  ([S-3640]). The context menu offers Refresh.
- **[S-562]** An empty `accountIds` means every calendar account (later ones too — the Mail
  pattern); the menu offers All accounts or a choice ([S-20030], [S-20031]).
  Chosen accounts that were signed out are skipped; when none are left the widget says so with a
  link to ⚙ › Accounts.
- **[S-563]** Every value is read leniently: a wrong type or unknown name becomes the default
  instead of refusing the state. *(The hearth-era config fold-in that shared this tag is retired,
  [S-1050].)*
- **[S-564]** Week start Monday, Sunday or Saturday (the Iranian week, fa-IR) drives the month grid, the week view, the year's small
  months and the weekday header; the day and the agenda have none. It is the shared regional
  setting ([S-3770]), not a calendar's own: no calendar stores `weekStart`. Only the week calendar
  may start its columns on today instead, for itself alone ([S-3637]).

- **[S-565]** Provider datetimes: a zone (`Z`, `±HH:MM`, `±HHMM`, negative offsets included) is kept;
  a zoneless one is UTC. Cancelled events (Graph `isCancelled`, Google `status: cancelled`, iCal
  `STATUS:CANCELLED`) are not listed.
- **[S-566]** Colours: a fixed six-colour palette by fetch-target index; a valid `#rrggbb` override
  per calendar (keyed by calendar id, or account id for a default calendar) wins; provider colours
  are normalised (`#rrggbbaa` → `#rrggbb`, `""`/`auto` → none). Chips carry colour when more than one
  calendar is shown or an override is set. Birthdays use the caution hue.
- **[S-567]** Several calendars per account: under each chosen account ([S-20037]) the menu's Calendars line lists its
  calendars (Graph `/me/calendars`, Google `calendarList`, CalDAV home-set listing, read as [S-3746] says), a
  switch each, then under Calendar colors the shown ones' colours (Automatic or one of the six); an account with one
  calendar has its colour line alone. A CalDAV calendar's home set is the one it names, or its principal's; when it names
  neither (iCloud, issue 161) or one on another origin, the folder it stands in, if that lists it, and a refusal there is
  never the account's problem (`DavDiscovery.ListHomeAsync`). No selection means the default calendar;
  deselecting the last one goes back to it. Google signs in with `calendar.calendarlist.readonly`
  beside `calendar.events.readonly`, which reads events but cannot list calendars (original PR
  #172); a sign-in not granted the list scope (403) is offered its primary calendar.
- **[S-568]** Ranges: month = the six weeks it draws ([S-11544], the next month's days included, which show their events); week = its days ([S-2719], a whole week
  by default); day; year = 1 Jan – 31 Dec; agenda = its date range from today ([S-3636], 30 days
  with today by default). Requested from local midnight to local midnight (the classic app used UTC
  midnight); what decides them beside the kind and the anchor is one `CalendarPeriod` (week start,
  week days and first day, agenda days). The header title is the period ("October 2026",
  "28 Sep – 4 Oct", "Sun 4 Oct", "2026"; a one-day week reads like a day); the agenda's is the
  widget's name.
- **[S-569]** Back / forward step a month (day clamped), the week's period ([S-2719]), day or year (29 Feb clamped); the
  agenda turns by its days ([S-21898]). They are the header's two buttons ([S-7064], 24 with 16 glyphs;
  a narrow header folds them from the last). Today is the card menu's line while today is off
  screen (the agenda: past its first items) and the T key, no third header button (the header holds
  two). The widget follows today across midnight until the user pages away.
- **[S-570]** A day lists birthdays, then all-day events, then timed ones by start; an all-day
  event covers [first, end); a timed one shows on every local day it overlaps.
- **[S-571]** Agenda: grouped by day ([S-21898]), at most `agendaCount`
  entries within its date range ([S-3636]); an event spanning several days is listed under each day it covers (classic #155), one
  still running from before from today on; timed events already over are left out. A timed event's
  row shows that day's part of it (18:00–00:00, "All day" for a day it covers whole, 00:00–10:00).
  Rows are the shared list's event rows ([S-21616], [S-21872]).
- **[S-572]** Month cells (the family's tokens, [S-6703]): chips (Caption on the item layer's chip fill,
  the item's mark as a 2 px bar at the start, the one radius, lanes 4 apart) as many as fit, the
  overflow as "+N" beside the day number; on smaller cells up to three dots (4, 4 apart; two in narrow
  cells) plus a muted one; on the smallest the number alone, strong when the day has something.
  Today is the accent's round pill under its number. A birthday's mark is the tertiary role, never
  the caution colour (it is not a state).
- **[S-575]** Birthdays (when `showBirthdays`) come from Microsoft (`/me/contacts` `birthday`) and
  Google (People `birthdays`) accounts, held for a day. 29 February falls on the 28th in other
  years; the age is the one turned on that day, and none for a year before 1800 (Outlook's 1604).
  The same person in two accounts is one birthday. A refused address book is a header warning, not
  an error over the events.
- **[S-576]** iCalendar is unfolded and read by content line (quoted parameters, escapes, vCard
  groups); DURATION is honoured; nothing throws on bad input; organizer is its CN, else the address.
- **[S-577]** CalDAV asks the server to `expand` recurrences (instances come in UTC). A master the
  server did not expand is expanded here: DAILY/WEEKLY/MONTHLY/YEARLY with INTERVAL, COUNT, UNTIL,
  BYDAY (incl. ±n), BYMONTHDAY, BYMONTH, WKST, plus EXDATE, RDATE and RECURRENCE-ID overrides
  (moved or cancelled). Any other rule part shows the event once, at its start; at most 1000 instances.
- **[S-578]** A TZID resolves through Windows' zone of it ([S-24321]), then the object's own VTIMEZONE (offsets and
  yearly rules), then the local clock ([S-187]). A calendar URL from the config
  or a home set or principal from the server is only ever asked with the account's password when it
  is on the account's own origin (scheme, host, port).
- **[S-24321]** Windows' zone comes first (an IANA id through `ZoneCatalog`, [S-1480]; a Windows id as it is): a VTIMEZONE is
  a copy of the rules from the day the event was written, and an old series stood an hour off once a place changed its rules
  (Alberta, 2026). Of an hour that comes twice, the first. Tasks read their due times the same way.
- **[S-579]** vCards: FN (else N), the preferred EMAIL and TEL (`PREF=1` / `TYPE=pref`, else the
  first; `mailto:`/`tel:` values stripped), ORG's first part, TITLE, UID, BDAY (incl. `--MMDD`).
- **[S-580]** Contacts lists people from Microsoft (`/me/contacts`), Google (People connections) and
  CardDAV (`addressbook-query`) accounts in one list by name; the same person in two accounts once.
  Config: `accountIds` (empty = every contacts account), `layout`, `count` (the grid's columns are the card's, [S-14502]).
  Clicking selects (the keyboard's ring, [S-1288]), clicking the background clears. With no contacts
  account the card's Set up row says "Add an account to show your contacts" ([S-1862]).
- **[S-581]** *(The width fallbacks retired by [S-11406]: each layout states its own sizes.)* Layouts: list (monogram, name, role, address/number), compact (name and one field),
  details (table), grid (cells). Details narrower than 88 px a column fall back to the list, a grid
  under two cells to compact. The count is the header's neutral pill and folds with its extras
  ([S-7064]).
- **[S-582]** Details columns stay in canonical order (Name, Email, Phone, Company, Title); the last
  one cannot be turned off.
- **[S-583]** The list holds every person of the chosen accounts (owner, 2026-12-22, WR-124: "people should always all be
  shown"; the `count` setting is gone): each account is asked for the 1000 its shelf holds (`ContactRules.MostAsked`, [S-2640]).
- **[S-585]** Search matches name, email, company or job title, case-insensitively.
- **[S-586]** Monograms: one or two initials (the first and last word) in the secondary role on the
  subtle fill, round, 32 (48 in a grid on an expanded width); a person is not a data colour, so no
  hue of their own (G2, DECISIONS 6; was `hsl(hash(name), 38%, 34%)` with white initials).
- **[S-587]** Right-click a person: Copy name in the bar; Send email, Call (each further address and number under it, [S-23673]), Message, then Copy email, Copy phone. The
  one-person card has them on its card's menu ([S-23693]). `mailto:`, `tel:` and `sms:` are built only from a plain address or
  number (`ContactLinks`) and opened through `ShellLauncher.OpenContactLink`.
- **[S-588]** One shared source answers every widget, from the offline store ([S-2630], [S-2640]):
  the weeks around today are synced every 5 minutes and the whole year-each-way window every 6 hours,
  contacts every 15 minutes, calendar lists every 6 hours, birthdays daily; a sync already out is
  joined, a failure keeps the stored data and is held (an hour for sign-in / access refusals, 15
  minutes for a rate limit) unless the user refreshes. States: loading; no account (the Set up button, [S-1862]); account gone; sign-in or access needed (with the Accounts link);
  offline and service errors; nothing on. A failure of some accounts with data from others is a
  header warning that opens Accounts when the user can fix it.

*(S-574's fallbacks are retired: a calendar layout never becomes another ([S-2700]); S-581's and
S-584's size rules are refined by [S-1270] and [S-1275]; a month fetches and draws only the weeks
holding its days ([S-1264]).)*

Not ported: the per-widget header hide (the card owns the header), the reauth button that signed
accounts out (⚙ › Accounts is where sign-in is mended), the birthday-permission toast (there
is no toast pipeline yet; the header warning stays and opens Accounts), and birthdays from CardDAV
(the classic app had none either). Keyboard navigation goes through the shell's keyboard lease: see
[S-1269] / [S-1277] and [S-806] / [S-807].

## Weather: current conditions and forecast

Round 3 of `WeatherNow` and `WeatherForecast` (originals `weather-current`, `weather-forecast`). Both are modules
(`src/Widgets/Themia.Widget.WeatherNow/`, `.WeatherForecast/`, their own tags in their `SPEC.md`); this section keeps
what they share. Shared rules in `Themia.Sdk/Widgets` (`WeatherReport`, `WeatherData`, `WeatherGlyph`, `WeatherWords`),
the rows in `Themia.Sdk.WinUI` (`WeatherPlaceRows`), the store in `Themia.Core/Storage/WeatherCacheStore`; tests in
`WeatherCacheStoreTests`, `WeatherReportTests` (`S72x_`).

- **[S-720]** One open-meteo request per place carries the current block (temperature, feels-like,
  humidity, wind + direction + gusts, precipitation, pressure, cloud cover, UV), today and the next
  five days (high/low, sky, precipitation sum + max chance, max wind, max UV, sunrise, sunset),
  `timezone=auto`; no hourly block (nothing draws it). The forecast asks the same daily fields for
  1..14 days. Every value is range-checked; a missing daily block still yields a reading.
- **[S-721]** Day labels: "Today", then the culture's own abbreviated weekday (English while the app
  runs globalization-invariant).
- The Weather summary widget is its module's `SPEC.md` (`src/Widgets/Themia.Widget.WeatherNow/`, [S-24910]..[S-24914]); [S-722] moved with the readings into the weather facts family's (`src/Widgets/Themia.Widget.WeatherFacts/`, a widget a fact, [S-13900]).
- The Weather forecast widget is its module's `SPEC.md` (`src/Widgets/Themia.Widget.WeatherForecast/`, [S-21210]..[S-21216]).
- **[S-729]** The last good answers persist in the sealed `web` shelf of the offline store
  ([S-2660]; `schemaVersion` 1 inside, one writer, saved after each fetch that brought a new answer).
  At launch they are restored marked `Restored`: drawn at once, fresh only for their real age
  ([S-2662]); the card menu's Refresh line says that age ([S-7042]). A document
  of another schema or not JSON is refused whole (a damaged shelf is set aside, [S-2605]); entries
  older than 3 days, from the future, or without a temperature are dropped. A debug render never
  reads or writes it.
- **[S-730]** "Refresh" in both widgets' menus resets the back-off and bypasses cache freshness
  (`WebCache.GetAsync(force)`), still joining a request already in flight.
- **[S-2840]** The location is one line on the properties menu, a search ([S-3722], user request
  2026-10-19: no settings page), shared by the weather family (`WeatherPlaceRows.LocationLine`) and
  Sun and Moon (`SkyPlaceRows.LocationLine`, [S-3101]), both over `PlaceSearch.MenuAnswerAsync`:
  title "Location", the chosen place's city at the line's end (none: nothing); its submenu's box
  says "Search for a city". The box is only ever a question, never the choice: a pick stores
  coordinates + label. No Change mode; clearing is [S-2848]. The device's own location is the
  Use my location switch before it ([S-2850]); there is no app-wide default place to fall back to.
- **[S-2841]** Queries (`PlaceQuery`, Core): trimmed, runs of whitespace made one space, cut at 80.
  Typing searches 300 ms after the last keystroke once 2+ characters; Enter or the search glyph
  searches at once from 1 (津 is a city); text without a letter says "Type a place name" and asks
  nothing; emptying the box closes the list and cancels the search.
- **[S-2842]** Results: hits without a name, with a control character or overlong name, or without
  finite in-range coordinates are dropped (a bad region field is left out, not shown); the same
  place twice (name, region, county, country alike within 0.1°) is offered once; exact names first,
  then names starting with the query, then the geocoder's order (population); at most 6 of 10 asked.
  Each suggestion is the city over "region, country" (a region named like the city is not
  repeated); same-named places in one region add the county, and if that still does not tell them
  apart, " · lat, lon". The stored label is the city and that line.
- **[S-24327]** A full stop in a place's name does not count when the finds are ordered ("St. Louis", "St Louis"): between two of one name the
  service's order stands (#135). Test `PlaceLookupTests.S24327_`.
- **[S-2843]** The list itself says the state, as one line that cannot be picked: "Searching…" with
  a ring; "No places match “x”. Check the spelling or try a nearby town."; offline (no network:
  "You're offline…", not an error); any other failure "The place search isn't answering…" in the
  critical colour, logged. Every fetch status maps to exactly one of these (`PlaceQuery.Outcome`).
- **[S-2845]** One search at a time, a newer one cancels the older. Answers (places or no match) are
  kept for the session in a 32-entry LRU keyed by the query in any case and the app language;
  failures are not kept. The geocoder is asked in the app language (`language=`), through the
  guarded `WebFetch` and the source-generated JSON context only.
- **[S-2846]** The typed query is not stored: `WeatherConfig.Place` is gone (a half-typed word is not
  a place and must not title the widget).
- **[S-2847]** Debug renders: `--render editbar` opens the location searches and types into them
  against a fixture geocoder (`PlaceRender.UseFixture`); nothing touches the network.
  `--place-cleared` on `--render widget` clears the widget's place ([S-2848]): a Sun or Moon starts at
  Zurich. (The settings page's `--place-chosen`, `--place-query` and `--place-reply` went with it.)
- **[S-2848]** Clear (user requirement: a place can be cleared, not only overwritten). Every widget
  about a place implements `IPlaced` (`HasLocation`, `ClearLocation`): current conditions, forecast,
  air quality, rain, Sun and Moon. Under the location search's answers, Clear location
  (`Glyphs.Dismiss`, greyed while none is chosen, saying "Choose a place first") forgets the coordinates and the name (the
  location-name switch stays; Use my location goes off, [S-2850]) and saves. A cleared place is no place for every kind alike: the widget shows
  its Set up button ([S-1860]) with its view parked ([S-1881]), asks the sync for nothing, and a later
  pick starts a fresh view, so nothing fetched for the old place is drawn. No kind falls back to a
  default. Sun and Moon still start at Zurich; cleared, their coordinates are stored as `null` (always
  written, so they never read back as Zurich), their coordinate lines show nothing (their asks start
  empty), and a place typed into the coordinate lines counts as chosen (named by its coordinates
  when it has no name).
- **[S-2850]** **Use my location** (user request 2026-10-19), a switch every widget about a place
  has (`IPlaced.UseDeviceLocation`: current conditions, forecast, air quality, rain, Sun, Moon), on
  the first level right before the Location line (`DevicePlaceRows`, Windows' location glyph): on,
  the place is wherever Windows says the device is, and the Location search is not there (one source
  of the place at a time, [S-3718]); off again, the place chosen by hand, kept meanwhile, is back.
  The config stores the switch only, never the device's coordinates; it round-trips, a missing one
  reads as off. Setup ([S-1862]): a widget with the switch on is set up, place or not; Clear
  location turns it off with the place.
- **[S-24809]** **A new weather widget starts at the device's place** (owner, 2026-12-30: "as default for weather it should take the current
  location. not that the user has to set something up"): one placed anew, and the first-run desktop's, has **Use my location** on
  when it would else wait for a place (`DevicePlaces.StartHere`). One with a place of its own (Sun and Moon) or that needs none
  (Header), a pasted or duplicated one, and one in a stored state stay as they are. Windows asks its own question; refused, the widget says so ([S-2851]).
  Tests `DevicePlaceTests.S24809_`, `NoticesBootTests.S24809_`.
- **[S-2851]** One host service (`DeviceLocationService`, `Windows.Devices.Geolocation`) runs only
  while some view holds a widget with the switch on (`DeviceLocationInterest.Wanted`) and stops,
  forgetting the position, when none does. On start it asks for access (`RequestAccessAsync`,
  Windows' own prompt where it has one), reads one position (Windows' fix if under 30 min old, else a
  fresh one within 30 s), then hears only the locator's events: a move of 1 km or more and its status
  (location turned off or on in Settings). No timer, no polling. The state (`DeviceLocationRules`,
  pure): Off; Locating; Located; **Denied** (access refused, or location turned off: the menu says
  "Location is turned off in Windows settings" as a note under the switch and offers **Location
  settings**, which opens `ms-settings:privacy-location`; turned back on, it looks again by itself);
  **Unavailable** (no position to give, a failure: "Windows can't find your location right now"); a
  position held stays through a passing failure. While locating the note says "Finding your
  location…". A change is applied on the UI thread and is a state change for the cards, the sync and
  the menu. The manifest declares `location` ([S-1061]). A debug render never starts it.
- **[S-2852]** Privacy: a position is rounded to 0.01° (about 1 km) the moment it is heard, and only
  the rounded one is held, drawn, asked for or cached; a new one replaces it only after a move of
  2 km or more from it (so a reading wobbling across a rounding edge moves nothing). No coordinate is
  logged at any precision: the log says states only. Nothing is written to disk but the weather the
  sync keeps for the rounded place, as for any place.
- **[S-2853]** The widget reads a copy of its config at the device's position (`DevicePlaces.Resolve`,
  `IPlaced.AtDevice`): its view, its header's title ("My location") and its sync wants (`SyncInterests.From(state, device)`) alike, so no view
  knows where its coordinates came from; the stored config is never written by it. The name is "My
  location": the geocoder answers names, not places, so there is no reverse lookup.
- **[S-2854]** While the switch is on and Windows gives no position, the card's body is the widget's
  wait (`DevicePlaces.Waits`): the message ([S-18670]), Windows' location glyph
  and the sentence of the state (finding it,
  turned off in Windows settings, not available), the view parked as under Set up ([S-1881]), so
  nothing is fetched or drawn for a place it does not have and no other place stands in.
- **[S-2855]** Debug renders: `--render editbar --only select` draws `select-*-weather-device-located`, `-locating`,
  `-denied` and `-unavailable` over a stand-in state (`AppServices.DebugDeviceLocation`);
  `--device locating|denied|unavailable|located` on `--render widget` turns the switch on over one
  (located: Zurich). Neither asks Windows.
- **[S-2856]** **A click on the switch always answers** (owner, 2026-12-25: "sometimes when clicking it nothing happens. there should be a
  transitioning state / loading state immediately"). The switch turns and the note under it says "Finding your location…" behind a turning
  ring, and the card says the same, before anything is asked of Windows: the service asks once the frame that shows it is drawn, and all
  but the access question runs off the UI thread. A switch turned on while Windows gives other widgets no position (Denied, Unavailable) looks
  again (`DeviceLocationRules.Wanted`, `joined`); one that joins while a position is held has it at once. Over several widgets that differ the
  switch shows off and one click turns it on for all, whichever comes first (`WidgetMenuLines.Toggle` stores what it is asked for). Tests
  `DeviceLocationTests.S2856_`, `DevicePlaceTests.S2851_`, `SharedRowLinesTests.S11751_a_mixed_switch_`.
- **[S-23822]** **Not read yet is no failure** (owner, 2026-12-25: "when using automatic location it shows the ! sign on the topright
  immediately on my desktop"). While the first position is read the card says "Finding your location…" and nothing else: a locator that
  says it has nothing yet (Windows' does as it starts) and an access answer that says neither yes nor no (Unspecified, an app without a
  package) counted as a failure and a denial. Only the read's own end is one: refused is Denied, timed out or none is Unavailable. A
  position held stays through anything but location turned off. On the card, Denied has a button that opens Windows' location settings,
  Unavailable a Retry; a Refresh and the network coming back ask Windows again too (`DeviceLocationRules.Again`). Tests
  `DeviceLocationTests.S23822_`.

Needs a live pass (Use my location): the switch turned on, off and on again quickly; Windows' permission prompt in the packaged build and the
unpackaged one; location turned off for the device and for Themia in Settings, then on again while
Themia runs; a laptop moved more than 2 km (or a changed Wi-Fi place); no Wi-Fi to place it.
- **[S-733]** Reading glyphs, checked against the font: droplet EB42, thermometer E9CA, wind E7BC;
  layouts: list E8FD, columns E8C0, grid E8A9.

Not ported: wind in mph for °F (the original had none either); a gradient fill on the range bar
(solid accent, as every other bar in the app); the refresh stepper (fixed choices app-wide).

## Tasks: using the whole tile, and the rest of the original

- **[S-780]** *(Its ladder retired by [S-2440] and [S-11580]: the list's rows, lines and add row are its config's.)* Tasks ladder (the kit's check look, `KitChecks.Plan`, [S-7037], from the card's `WidgetArea`) on the family's
  rows ([S-6711]): one task always; rows of 28, or of 40 with the list's name under Today from a
  regular tile ([S-789]), never taller for a long title (one line, the tooltip has it whole); the
  add footer ([S-3850], one row of 28) from Regular height, and at any size under an empty list
  (never while a filter narrows the list, [S-611]); the list takes the rest (no summary strip,
  [S-783]). The header's list picker ([S-614]) is the kit header's button, folded by the header.
  The due is the row's value: none on an XS tile (both axes Compact), only Overdue/Today in a
  Compact-wide column, the short label otherwise, label plus date ("Overdue · 2 Oct", "Thu 8 Oct")
  from Expanded × Expanded. An open overdue task's check rings in the critical colour, its due too.
  With no task account the Set up row says "Add an account to show your tasks" ([S-1862]).
- **[S-781]** *(Amended 2026-11-20 by [S-14810]: the viewport is the room, its last line cut by it, never ending in a
  section heading, `KitChecks.ViewEnd`; was: whole lines only.)* The list's viewport never ends in a section heading and the lines near its bottom fade while more is below: row opacity, not a
  painted gradient, because the card may be transparent. Without an add row the list's foot padding
  goes to rows.
- **[S-782]** The kit's rows in columns ([S-21600]) are filled across and then down, a group's heading over all of them on a line of its own
  (`KitChecks.Places`). Tests `TaskLayoutTests.S782_`.
- **[S-784]** Completed tasks (when shown) follow the open ones, each part in its own order, under a
  "Completed · n" heading from Expanded height.
- **[S-786]** Drag a row to reorder it (classic S-54): a press arms a drag after 5px (never on the
  marker, never while an editor is open); the lifted row follows the pointer and the rows it passes
  make way (into a slot over its middle half, within its own section); the list scrolls a little when
  the pointer nears an edge; letting go commits once through the same write as Alt+Shift+Up / Down; a lost
  capture puts the rows back. In edit mode the card captures the press and moves the widget instead.
  Redraws wait for the drop.
- **[S-787]** Keyboard (classic S-33..S-37, S-50 F2): a click in the widget takes the shell's
  keyboard lease ([S-808]) and a click on a row focuses it; Up/Down/Home/End move without wrapping,
  Enter renames (the kit's primary action, [S-616]), Space ticks, Delete deletes, F2 renames, Escape (and the lease ending) gives the keyboard back; the
  focused row wears the kit's ring ([S-1288], laid over the row so it moves nothing; it was the
  system focus rect); a redraw keeps the focus on the same task, or the row now in its place.
- **[S-1981]** Space ticks the focused task, and Page Up / Page Down jump ten rows (`KitKeys.Decide`,
  clamped; from no row, the first). All widget keys: Widget keys (WIDGET-KEYS).
- **[S-788]** Tab in a rename box commits and opens the next task's box (none past the last); in the
  add box it commits and keeps it open; Shift+Tab commits and closes (classic S-56).
- **[S-789]** Under Today on a panel each row names its list (the account's lists, cached).

## Calendar and contacts: the whole tile

The Calendar's layouts and the Contacts ladder ([S-660] API), the Outlook hand-off and the key maps.
Rules in `Themia.Core/Office/CalendarFit.cs`, `CalendarRules.cs`, `CalendarLinks.cs`, `ContactRules.cs`
(tests `CalendarFitTests`, `CalendarRulesTests`, `ContactsFitTests`); views `CalendarView*.cs` (one
partial per layout), `CalendarData.cs` (the data seam), `ContactsView.cs`.

- **[S-1264]** *(Its weeks retired by [S-11544]: six weeks always; the names and times by column stand.)* Month: weekday names ("Mon") from 64 px columns; chips lead with their start time from
  100 px cells (classic S-44); a chip line is a Caption line and 4 under it at every size; only the
  weeks holding a day of the month are drawn (4–6 rows), all of them where every week's number line
  fits, else the weeks that fit around today ([S-2702]).
- **[S-1268]** Opening an event: a Microsoft account's event opens `ms-outlook://events/{id}` when
  Outlook's protocol is registered (one cached check shared with Mail, `ShellLauncher.OutlookInstalled`),
  else the provider's https page; the provider comes from the event's account, never the link's
  domain. Only https (no user info) and `ms-outlook://events/<percent-encoded>` pass
  `CalendarLinks.IsLaunchable`, re-checked by `ShellLauncher.OpenCalendarLink`.
- **[S-2701]** The view reads its data through one seam, `ICalendarData.LoadAsync(config, first,
  last)`, for exactly the range its layout covers ([S-568]): the live one wraps the shared office
  source; the render's fixture is another ([S-2711]).
- **[S-2703]** Bars (`CalendarFit.Bars`): in a month row every item is a one-line chip, and in the
  week's band every all-day or multi-day event and birthday; an event over several days is one bar
  across them, squared off where it runs past the row. Lines are packed from the first column, the
  longest first; what a day's lines cannot hold is its "+N". A timed event ending at midnight is
  one day.
- **[S-2707]** *(Its arrangements by size retired by [S-11542]: twelve months, 4 × 3, as large as the card; the marks
  stand.)* Year (`CalendarFit.Year`): twelve small months in the arrangement of 4×3, 3×4, 6×2, 2×6, 12×1 or 1×12 with
  the largest day cell, preferring cells that hold numbers (a caption line) and then a weekday row; under 4 px it falls
  back to 6, 4, 3, 2 or 1 months around the current one, inside the year. The current month's name is primary, the
  others secondary (never the accent). Number cells: today the accent disc, a day with something a strong number over a
  2 px stripe of its first item's colour, the selected day ringed (a hairline). Square cells: filled with that colour,
  today ringed. Every day's items on hover. XS shows two months, the rest twelve.
- **[S-2710]** Key map (`CalendarFit.Key`), every layout: Left / Right and Page Up / Page Down step
  the layout's unit (month, week, day, year, agenda page); Up / Down the cursor day a week (month,
  week); Home today; Enter the cursor day's first event (the agenda page's first; none in the year).
  The header's arrows show in every style (the header folds them where it is short of room, [S-11540]).
- **[S-2719]** Week days (`CalendarRules.WeekFirst`, `WeekStep`): the week shows as many day columns as its card's
  width holds ([S-3637]) from the first day of the week or from today. Its periods are laid end to end from today (from
  today) or from the start of today's week, one step apart: its own length from today, else whole weeks (5 days step
  Monday to Monday, 14 days two weeks). The period on screen is the one holding the anchor, so following today keeps
  the next days rolling, a day selected inside the period moves nothing and one outside pages to its period ([S-3621]).
  Columns share the width, so fewer days are roomier columns; with titles in the week the least width is the days' × 96
  ([S-11546]).
- **[S-1270]** *(Its size rule retired by [S-11406]: what each layout shows is its config's.)* Contacts list rows are
  Row blocks ([S-6711]): one, two or three lines as the config states ([S-6712]): the name primary; then the role (else
  the address, else the number) secondary; then the address (else the number) tertiary. Every row of a render is one
  height (28, 40, 56). Rows flow into columns of 240 px (up to 4), row-major; the 32 monogram leads from 180 px
  columns; the rows that fit whole in the view's area less the card's bottom inset and the search box show, the rest a
  scroll away under the fade ([S-1281]).
- **[S-1271]** *(Its size rule retired by [S-11406]: what each layout shows is its config's.)* Compact rows are one line: the name and, from 240 px columns, the one field (address,
  else company, else number) as the row's value, secondary and end-aligned.
- **[S-1273]** *(Its size rule retired by [S-11406]: what each layout shows is its config's.)* Grid cells were the family's `Row.Cell` ([S-6713]; desktop icon cells since [S-19900]): the monogram (32, 48 from an
  expanded width) over the name in Caption, each the icon and 24 either side wide, 12 apart, whole
  lines only.
- **[S-1275]** *(Its size rule retired by [S-11406]: what each layout shows is its config's.)* Search box: always from 220 px tall; from 128 a header search button (one of the kit's
  24 header buttons, [S-7064]) opens it (it folds away again when left empty); below 128 none. A
  typed query keeps the box open. The box is one control of 32 at the card's inset, 8 over the list. *(Retired by the
  head's search, [S-18803]: the box, its button and the card menu's Search are gone.)*
- **[S-1277]** Keys (classic S-31/32), `ContactsView.HandleKey`: Up/Down move the selection through the
  people on screen (from none, Down picks the first, Up the last), Home/End jump, Escape clears, Enter
  writes (else calls). A click anywhere else — another widget, the desktop, another app — ends the
  keyboard lease the widget holds from the selecting click, which arrives as Escape and clears the
  selection (classic S-38; [S-807]).
- **[S-1983]** Page Up / Page Down move the selection ten people (`ListKeys`), and type-ahead ([S-1980]) over the names
  on screen selects the person typed.
- **[S-1278]** vCard 2.1 quoted-printable: `ENCODING=QUOTED-PRINTABLE` (or the bare parameter) values
  are decoded in UTF-8 or Latin-1 (`CHARSET`), across `=` soft line breaks; bare 2.1 parameters join
  `TYPE` (so `TEL;CELL;PREF` is preferred). Lenient: a stray `=` stays.

## Calendar: five styles and shared dates (CAL-SPLIT)

*(Since 2026-12-08 the layouts are five kinds again, the calendars by timespan: the Calendar module's `SPEC.md`,
[S-17683]; what follows holds for each of them.)* The calendar's layouts were its five styles, and the calendars on one
view share the day selected and the event pointed at. Configs and their descriptors in the module, over the SDK's
`CalendarConfig`; the sharing rules in `Office/CalendarShare.cs`; provider reading in `Office/OfficeWire.cs`,
`Office/CalendarRules.cs`, `Office/IcsEvents.cs`. One view, `CalendarView*.cs` (`CalendarView.Links.cs` for the links),
one set of menu lines, the SDK's `OfficeMenuLines`. Tests `OfficeConfigTests` (`S36xx_`), `CalendarDaysTests`,
`CalendarShareTests`, `CalendarProviderTests`.

- **[S-3601]** One set of menu lines for every calendar widget (`OfficeMenuLines`: the calendar, Next
  meeting): accounts and their calendars with colours ([S-562], [S-566], [S-567]) and birthdays,
  plus only what the calendar's style uses ([S-3641]). No calendar stores a week start ([S-564]).
- **[S-3602]** One data seam and one sync for every style ([S-2701], [S-588]): two calendar widgets on
  a desktop ask the same shared source and store, never their own.
- **[S-3636]** The agenda's date range (`CalendarAgendaConfig.AgendaDays`, 1–365, 30): how many days it
  covers from today, today included; it replaces the fixed 30 days in the one range path
  (`CalendarRules.ViewRange`). It is set by a slider with nine stops, Today to
  365 days ([S-20387]); the length (`agendaCount`) still caps the entries within
  it. A value out of range is brought inside it at load and logged.
- **[S-3637]** The week's own days (`CalendarWeekDaysConfig`: the week's, `calendarWeek`, and the week strip's, `calendarStrip`, [S-19200]): `weekFrom` (`week`, the regional first day of the week,
  or `today`); always seven ([S-17685]; [S-14502]: no `weekDays` stored, a state file's is dropped loudly). Setting:
  "Starts on" (Week start (Monday) or Today). It overrides the regional week start for this widget only and
  stores no `weekStart`; an unknown first day falls back to the week start at load.
- **[S-3640]** *(Replaced by [S-17683], 2026-12-08: a kind a timespan, the month keeping `calendar`.)* One kind, **Calendar** (`Calendar`, 71, `CalendarWidgetConfig`, discriminator
  `calendar`, 340×260, glyph E787, Popular and Calendar & mail's first row), with five styles
  ([S-6000]; `CalendarStyle`, stored as `"style"`, menu order): **Month** (the default, E787),
  **Week** (E8C0), **Day** (E8BF), **Year** (EA89) and **Agenda** (E8FD). Month calendar, Week
  calendar, Day calendar, Year calendar and Agenda were five kinds (71..75); a state file holding one
  drops that widget at load like any unknown kind ([S-1050]). The style is the layout
  (`CalendarConfig.Layout`): each style keeps its own size ladder ([S-2702]..[S-2709]), and the
  range it loads (`CalendarRules.ViewRange`), its paging unit (`Step`), its title and its keys
  (`CalendarFit.Key`) follow it. A style change re-draws from the data in hand, loads the new range
  when it differs, starts the agenda on its first page, anchors a dated style on the selected day
  ([S-3621]) and publishes the new range (an agenda clears its own, [S-3625]); the selected day and
  the hovered event keep working across calendars of any styles on a view ([S-3620]..[S-3624]).
- **[S-3641]** *(Since [S-17683] each kind's config holds the shared keys and its own alone; the lines below are
  its kind's: `ShownSettings`.)* The config holds what every style shares and the union of the styles' own fields
  (`weekFrom`, `agendaCount`, `agendaDays`); a style reads only its own
  (`Period`: a month, day or year is the week start alone). The menu shows only the
  current style's rows (`CalendarWidgetConfig.ShownSettings`, [S-6070]): Week: "Starts on" (its days are the card's, [S-14410]);
  Agenda: its date range and "Agenda events"; Month, Day, Year: none; then birthdays for every style.
  Picking another style rebuilds the page ([S-6071]).

Provider events ([S-560], [S-565]), as real calendars send them:

- **[S-3610]** A Graph change round (`calendarView/delta`) can name an event without sending it: an
  item without `isAllDay` (and so without its subject) is a change notice, not an event
  (`OfficeWire.FromGraph` gives none). `OfficeWire.SortGraphChanges` sorts a round into whole events,
  ids that left (removed, or cancelled) and notices; each notice is read again by id
  (`me/events/{id}` with the calendar view's `$select` and `Prefer: outlook.timezone="UTC"`; a 404
  leaves), and more than 25 read the window whole instead. A failure there fails the round, so its
  cursor never moves past an unread change. Folding a notice in had blanked the title ("No title")
  and made an all-day event a timed one from UTC midnight to UTC midnight: two local days east of UTC.
- **[S-3611]** All-day events are dates, never instants: Graph's `isAllDay` dates and Google's
  `start.date` / `end.date` are read by `CalendarRules.ParseAllDayDate` — a bare date or a midnight as
  written; a date-time that is not a midnight (the event's own midnight written in UTC, "30 Sep
  22:00" for 1 Oct in Zurich) is the nearest midnight. The end is exclusive: a one-day event covers
  exactly its day in every zone, and a stored one still does.
- **[S-3612]** iCalendar: a `VALUE=DATE` event covers [DTSTART, DTEND); Outlook's
  `X-MICROSOFT-CDO-ALLDAYEVENT:TRUE` (or `-MSNCALENDAR-`) on wall-clock midnights is a date too, never
  read through its TZID; a folded, escaped SUMMARY reads whole. An event with no title is untitled
  (empty), for the widget to word in the user's language ("No title"), never an English placeholder.

Shared dates and events on a view ([S-3300], [S-3311]):

- **[S-3620]** A click on a day in the month (its cell), the week (its column head) or the year (its
  day) selects it on the view (`SelectedDate`); a click on the selected day lets it go
  (`CalendarShare.Toggle`), and so does Escape. The selected day is outlined in the month (with chips: its
  number ringed and its cell filled, so no outline crosses a chip spanning it), underlined in the
  week, ringed in the year (a day with something keeps its stripe inside the ring), its heading in the accent in the agenda. A selection stays when the
  widget pages and when the view is switched away and back; nothing is persisted.
- **[S-3621]** Every calendar on the view follows the selected day: the month, week, day and year
  anchor on it (`CalendarShare.AnchorFor`), paging only when it is in another period, so the day
  calendar shows the day picked in the month or the year. A widget that joins a view reads the
  selection there at once.
- **[S-3622]** The agenda keeps its own range (its date range from today, [S-3636]) and scrolls to the
  selected day: the first event on or after it (`AgendaLines.First`); a day after every event moves nothing.
- **[S-3623]** The event under the pointer is shared (`HoveredEvent`, `EventLink(account, calendar,
  id)`, a hover): while it is pointed at in one calendar, every other calendar that draws it
  keeps it whole and lets the rest step back ([S-24531]; `CalendarShare.Ties`), without a
  redraw; a calendar that does not draw it changes nothing; the same provider id in another
  account or calendar is another event. The hover goes when the pointer leaves, the chip is redrawn
  or its widget leaves ([S-3304]).
- **[S-3624]** The keys' cursor day is the selected day: Up / Down move it a week (from the selection
  when it is on screen, else from the anchor, `CalendarShare.Step`) and publish it, so the other
  calendars follow as for a click; Enter opens its first event.

## Mail: the whole tile

- **[S-1281]** Bottom scroll fade, shared (`Widgets/ScrollFade` + Core `ListFade`): while the list
  continues below the viewport, the row its bottom edge cuts fades, to 0.35 opacity at the least (the Tasks
  floor, [S-781]); a row that stands whole is plain ([S-21608]); scrolled to the end every row is whole. Opacity per row, never a
  gradient over the list (the card can be transparent). Event-driven: scroll, size, one layout pass
  after a rebuild. Used by Mail.
- **[S-1288]** List keyboard navigation, shared (`ListKeys`): a click focuses a row (an inset 1.5px accent ring every
  row reserves, so nothing moves); Up/Down step, Page Up/Down jump 10, Home/End go to the ends, Enter opens, Delete
  deletes (Mail, where the account allows), F2 renames (lists that rename), Escape lets go. With no row focused a
  movement key lands on an end. The focus follows its item across redraws and moves to the row that took its place when
  the item left. Keys reach a view only once the shell's keyboard lease (WP11) makes the surface take the keyboard; the
  views' `KeyDown` handlers are in place for it. Clearing the focus on a click outside or on app blur is the lease's
  job.

Not ported, deliberately: main's low-level keyboard hook for list focus (the lease replaces it).

## Feed, stocks and the web widgets: parity and the whole tile (OFF-E)

Ported from `widgets/online/{rss,stocks,video-stream,web-element}` on main, renumbered; the rules
live in Core (`NetworkGuard`, `NetworkCacheStore`) and the SDK (`FeedParser`, `SiteIcons`,
`MarketSearch`, `MarketQuote`, `ExchangeTime`), tests in `FeedWidgetTests`/`FeedParserTests`/`StockWidgetTests`.
Rss and Stocks are modules (`src/Widgets/Themia.Widget.Rss/`, `src/Widgets/Themia.Widget.Stock/`, the stock and the exchange rate in one, their
own tags in their `SPEC.md`).

- **[S-1300]** Feeds and quotes survive a restart (classic S-23/S-29): the last good answers are
  saved to the sealed `web` shelf of the offline store ([S-2660]; never in an export;
  schema-versioned; one writer; saved after each fetch that brings a new answer). At launch they are
  read back before the windows are built and marked restored: drawn at once, fresh only for their
  real age ([S-2662]), which the card menu's Refresh line says ([S-7042]), so a fetch follows once the widget's interval has passed. A widget shown takes what
  the feed sync holds at once (fixed: an Rss widget said "Loading" until its feeds' next fetch). Entries older than 7 days, from the future, or not a usable feed/quote are
  dropped; feed links are re-checked; a corrupt file is set aside as `.corrupt`. Only the app wires
  it; a debug render never reads or writes the user's file. This reverses the earlier "in memory, so a
  cold start never shows old data as current" note: the Refresh line says how old it is.
- **[S-1301]** Network guard (classic `netguard::check_url`, S-08b): an address that comes from a
  user or a stranger and is then fetched by the app — every feed, every feed item's site icon, a
  pinned web page in the renderer and the picker — is refused when its host is, or resolves to
  (every address, not the first), loopback, private (10/8, 172.16/12, 192.168/16), link-local
  (incl. 169.254.169.254), CGNAT 100.64/10, 0/8, 240/4, a documentation range, ::1, ::, fe80::/10,
  fc00::/7 or 2001:db8::/32 (IPv4-mapped judged as IPv4). Feed requests follow redirects themselves
  and check every hop; https→http is refused. An unresolvable name is refused unless a proxy will
  resolve it (classic NG-07), but an IP literal is checked even then. No switch: the local network
  is reached only for the host of an address the user typed ([S-3840]). A refused feed says so in the
  widget ("x is on the local network. Themia goes there only for an address you typed yourself").
  Every request, the camera stream and the fixed public services included, connects through the
  guard ([S-960]), and the loopback hardware monitor is reached as "this machine only" ([S-967]).
- **[S-1304]** Site icons (classic S-26/S-27, the Google s2 service replaced): fetched from the site
  itself, `scheme://host[:port]/favicon.ico` of the item's link — no third-party service. Guarded
  ([S-1301]), 64 KB cap, the bytes must be ICO/PNG/GIF/JPEG/BMP (not HTML, not SVG), one request per
  origin per session shared by every row and widget, a missing icon retried after 6 h; decoded at
  2× the 16px drawn size. A globe stands in until it arrives or when there is none.
- [S-1302], [S-1303], [S-1305], [S-1306]: moved with the Rss widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Rss/`).
- [S-1307], [S-1308], [S-1310], [S-1311], [S-2770], [S-6165], [S-6166], [S-2776], [S-2777]: moved with the Stocks widget into its module's `SPEC.md`, now the price's (`src/Widgets/Themia.Widget.Stock/`; its chart its graph, [S-21121]).
- **[S-1309]** Times on the chart are the exchange's (classic S-36): Yahoo's `gmtoffset` and
  `timezone` ("EDT") — not an IANA lookup, which needs ICU the app does not ship — "09:30" for 1 day,
  "Tue 15:00" for 5 days, "Mar 4" beyond, with the year from 2 years; local time when the reply has
  no offset. The badge and the chart (whose times are drawn on it) say which zone in their tooltip.
- **[S-2775]** One baseline for the colour, the change and the line (`MarketQuote.Trace`): the
  change is the price against the start of the shown range, and the line starts at that same
  point, so a falling colour never sits over a rising line. A listed symbol's baseline is Yahoo's
  `chartPreviousClose`, the close just before the range's first bar (the previous session's close
  on 1 day); `previousClose` may stand in on 1 day only (`ListedBaseline`); without either, the
  first bar. The baseline is drawn as the line's first point (at the first bar's time) when it
  differs from it. A coin's change is over its chart's series, from its first price; CoinGecko's
  24-hour change stands in only on 1 day without a series (`CoinTrace`). Fixed bug: the change was
  measured from the previous close while the line began at the day's first bar, so a day that
  opened below the close and climbed back part of the way (AAPL) drew a rising line in red; coins
  showed a 24-hour change over any range. The colour follows the regular-session price; a dashed
  extended-hours tail has its own line and colour ([S-1308]).
- **[S-20920]** **A quote is in the whole currency** from where it enters (`MarketQuote.Listed`, the one reader of a listed
  symbol's reply): a venue that quotes in hundredths (GBp/GBX → GBP, ZAc → ZAR, ILA → ILS, USX → USD) has its price, its
  baseline and every bar with its open, high and low divided by 100 and its tick given two decimals more (412.34 pence is
  4.1234 pounds), so nothing after it sees a minor unit; the change is the same percentage. The code's case is read before
  it is folded. Fixed bug: "GBp" was upper-cased to GBP first, so 1,234 pence was shown, and a holding counted, as 1,234
  pounds. The stored quotes' schema is 2 for it: a document of 1 may hold pence named as pounds and is not restored
  ([S-1300]). (Tests `S20920_`.)

Not ported, on purpose: RSS feeds as shared *connections* and the classic "Manage connections" page
(S-08/S-29 — feeds stay a widget setting, recorded earlier); per-widget `label`/`hideHeader` (card
title and header placement); demo mode; single-click open of a feed item
(double-click, recorded); the original's IANA time-zone names in labels (offset + short name
instead, see [S-1309]).

## Web widgets: size ladder and overlay

Round 3 parity and layout for the video stream widget (package OFF-E): the widget is a module of its
own now (`src/Widgets/Themia.Widget.VideoStream`); the overlay it had ([S-1312]) is retired there.

- [S-1313]: moved with the Video stream widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.VideoStream/`).

Not ported, on purpose: a compact header for the video stream (its title bar is every list's, at the
top by default); camera credentials ([U-03]) — the original had
none, so basic-auth streams stay unsupported and an address with a user name or password is
refused (the settings note says so); a save-current-frame button at XL (an audit suggestion, not
the original's); frame rate for MP4/HLS (the player exposes no per-frame arrivals); the hover strip
in a debug render (a render cannot hover).

## Weather, sky and money as atoms (ATOMS-SKY)

Owner's decision 2026-11-12 ([S-2438]): the weather, sky and money widgets are split into atoms, each
one thing at its own size, and the old cards come back as ready-made groups ([S-2470]). Owning files:
`Themia.Sdk.WinUI/Widgets/SkyFeed.cs` (how an atom follows its answer), `SkyParts.cs` (`SkyMoonDisc`),
`Themia.Core/Model/ReadyMadeGroups.cs` (the recipes); each atom's own `SPEC.md`; the facts
are single metrics (METRICS). Tests: each module's, `ReadyMadeGroupsTests`.

- **[S-11171]** **One answer, one path.** The atoms that read the background sync (the weather's
  reading, forecast, air, rain) follow it through one helper (`SkyFeed`): it tells the sync what is on
  screen, hears its key, keeps the newest answer through a failure ([S-7042]) or the state to say
  ([S-6734]), redraws on the cadence's tick and asks again when the language or the shared unit
  changes. Atoms of one subject at one place read the same answer, so they agree to the digit; the sky
  atoms compute from the same astronomy (`Themia.Sdk/Astronomy`) at the same instant.
- **[S-11172]** **The family's ready-made groups**, each the old card's atoms touching as one panel
  (the first carries the header, the others none; [S-2472]): **Weather** (the reading over its facts),
  **Sun** (the answer and its path, given the header, over its times), **Moon** (the answer over its times), **Air quality** (the index over its readings),
  **Weather facts** (every weather fact, [S-14607]), and
  **Weather station** (the reading, its facts, the forecast and the rain, stacked: the seed once
  called Weather). Each atom of a recipe starts at its kind's default place rule ([S-2470]: the
  weather's none, the sky's Zürich); the previews and `--render recipe` draw every atom at the one sample
  place (`SamplePlace`) on the sample day.
- **[S-11801]** **One spelling of the place**: the sky's default place is "Zürich"
  (`SkyPlaceConfig.DefaultPlace`), as the sample place (`SamplePlace.Name`) every weather preview names,
  so a weather atom and a sky atom side by side say the same town (the sky said "Zurich").

## Offline sync (SYNC)

The account and web widgets draw from a store on this PC that background syncs keep filled, instead
of asking the network themselves. Owning files: `Themia.Core/Sync/*` (vault, sealing, shelves,
queue, schedules, merges, interests), `Themia.App/Services/Sync/SyncHost.cs` (key, network signal),
`Services/Mail/MailService.cs`, `Services/Office/AccountOfficeSource*.cs`, `Services/Tasks/TaskService.cs`,
`Services/Web/{AnswerSync,FeedSync,WebSync,NetworkCache,WeatherService,WebCache}.cs`. Tests:
`OfflineSyncTests`, `SyncHousekeepingTests` (`S26xx_`).

- **[S-2600]** One offline store per host (`SyncHost`, `AppServices.Sync`). Mail, calendar, contacts,
  tasks, feeds, weather and quotes have one sync service each, which is the only code that asks a
  provider for them; widgets read what is stored through the service's subscriptions
  (`IMailFeed.Updated`, `IOfficeSource.Changed`, `TaskFeed.Changed`, `FeedSync.Updated`,
  `WebSync.Updated`). A view switch, a card rebuild, a
  resize, a restart and a lost network all draw the stored copy at once and ask nothing.
- **[S-2601]** The store lives in `%LOCALAPPDATA%\Themia 2\sync\` for the app's own state, and in
  `sync\` beside any other state file (a portable or test profile takes it along, as it takes its
  accounts). A host over a detached state (every debug render) gets a detached store: nothing read,
  nothing written. It is never in an export or the settings file.
- **[S-2602]** Every shelf is sealed with AES-256-GCM (`SealedBlob`: `TSB1` · 12-byte random nonce ·
  16-byte tag · ciphertext) under one random key per install; the associated data is the shelf's
  `kind|owner`, so a shelf copied over another account's does not open. Chosen over DPAPI per shelf
  because shelves are rewritten after every sync and can be megabytes: one key in memory, no per-call
  derivation, and the format is tested in Core.
- **[S-2603]** The key is 32 random bytes sealed with DPAPI for the current Windows user in
  `sync\vault.key` (written temp + move). A key that does not open here (another user, another PC,
  damage) is set aside as `.corrupt` and replaced; the shelves it sealed then fail to open and resync
  ([S-2605]). A key that cannot be made leaves a detached store for the run, logged as an error;
  nothing is ever written unsealed.
- **[S-2604]** A shelf is one data kind (`mail`, `calendar`, `contacts`, `tasks`, `web`) for one owner
  (an account id, or the web caches), in `<kind>-<first 16 bytes of SHA-256(kind|owner), hex>.shelf`,
  so no address appears in a file name. Each document carries `schemaVersion` and `owner` and is
  source-generated JSON (`SyncJsonContext`).
- **[S-2605]** Load tells absent from unusable: no file is a fresh owner, synced on first need; a
  file over 64 MB, not sealed, not opening with this key and context, not JSON, of a newer schema or
  another owner is logged, moved aside as `.corrupt` (one copy kept) and the owner resyncs. A sound
  shelf of an **older** schema is a stale cache, not damage: logged at Info (no notice), left for the
  resync's first save to replace, and the owner starts empty and resyncs, change cursors included.
  A kind's schema is bumped when what earlier builds stored cannot be trusted: the calendar shelf is
  v2 because v1 could hold Graph delta notices stored as untitled events and all-day events stretched
  over two days ([S-2632]); only the calendar shelves start over. The task shelf is v2 because v1
  held no completion dates ([S-612]) and its Graph change cursors never asked for them. A file
  that cannot be read (locked) is left in place and the owner starts empty for the run. Every shelf
  that opens is validated by its kind's rules ([S-2621], [S-2632], [S-2641], [S-2651]); what is
  dropped is counted in one log line.
- **[S-2606]** Writes are queued per shelf (the newest snapshot replaces a queued one) and drained by
  one background writer: serialise, seal, temp file, move over the shelf. A failed write keeps the
  previous shelf whole. The app flushes the queue on exit. Shelf objects handed to the writer are
  built fresh per save and never changed after.
- **[S-2607]** Signing an account out purges every kind of its shelf and their set-aside copies
  (`AccountService.SignedOut` → `SyncVault.Purge`), through the same queue, so a write already out
  lands first and none queued after resurrects it; a sync that finishes for an account no longer
  signed in does not save.
- **[S-2608]** What is synced is what every widget in every view needs, shown or not
  (`SyncInterests.From(state)`): each Mail widget's accounts, folder and count, each calendar's
  accounts and calendars (and birthdays), each contacts widget's accounts, each account task list
  (and Today), each feed address, each weather place and each Stocks symbol. The services hear only a real change of these (`Key()`), not every
  state write. A view the user switches to is already synced. This is the second exception to
  [S-1880] (after screen time): syncing continues for hidden views, on the shared ticker, which stops
  while the desktop is hidden; what no widget reads any more stays stored but is not synced.
- **[S-2609]** Each synced item has a `SyncSchedule`: at start it is due only when its stored copy is
  older than its interval (so a restart a minute after a sync asks nothing); after a success the
  interval; after a failure the shared `Backoff` (a 429 far longer, a refusal only the user can mend
  held an hour, [S-588]); when Windows reports a network again (`NetworkAvailabilityChanged`, or an
  address change on a live network) every wait that was only about the network ends; Refresh goes
  now unless the provider said "slow down". Showing a widget is not a trigger, except for an item
  never synced at all.
- **[S-2610]** Changes (mark read, move, delete a message; complete, reopen, rename, delete, add a
  task; rename a task list, [S-614]) show at once and wait in the owner's queue, persisted in its shelf (`PendingWrite`), until
  the provider has them. Strictly in order, head only, one at a time. Offline, unreachable, timed
  out, throttled, the server's trouble or a sign-in to mend: kept and retried after 30 s, 1, 2, 4 …
  30 min (or at once when the network returns); refused (gone, forbidden, malformed): taken back and
  the header says why. At most 500 queued; the next is refused in words. A queue restored at start
  is shown again and resent.
- **[S-2611]** A new change folds into what is still queued for the same thing: a second tick or read
  flag replaces the first, a rename replaces a rename (a list's rename a list's rename), a delete swallows the task's queued tick and
  rename, and a task created and deleted before either reached the provider leaves nothing. The head
  is never folded while it is on the wire. A confirmed create re-addresses later changes to the
  provider's id.
- **[S-2612]** A stored copy the last sync could not improve on says when it is from: "Work: No
  network · updated Mon 10:42" (contacts; the calendar by the kit's rule, [S-2664]), and the kit's
  one stale rule ([S-7042], [S-7064]) for Rss, Mail, Tasks ([S-615]) and the online widgets (weather now, the forecast,
  Stocks, exchange rates, air quality, rain): the header's problem glyph with one tooltip line per
  source and problem ("Work: No network · updated 10:42"), the age on the card menu's Refresh line
  ("Refresh · updated 4 min ago"), and no age drawn in the header (it was, in the caution colour
  when stale; decided, Q3). Mail's Refresh line says its age the same way ([S-559]). Times through `LocaleFormat`: a clock time today, weekday and time this week, else a
  short date. Changes that had to wait say "3 changes waiting to sync" in the header; a change on its
  way out says nothing.
- **[S-2620]** Mail: a shelf per account with the newest messages of every folder a widget reads, at
  the largest count asked this run (at most 50 a folder, [S-540]): id, sender, subject, date, read
  flag, the 200-character preview and the web link — never a body — plus the folder's counts and the
  queue. The probe/fetch rule of [S-546] decides when the list is fetched again.
- **[S-2621]** A mail shelf on load: listed folders only, each once; messages need an id, appear once
  and stop at 50; strings are cut to their bounds (preview 400, subject 1000); negative counts are
  dropped; the queue keeps mail changes whose folder is a known name.
- **[S-2622]** What a folder shows is the stored list with confirmed changes kept on top until a
  fetch that started after them lands, and queued changes on top of that, in order: a read flag sets
  the flag, a move takes the message out of the folder it was in.
- **[S-2623]** Incremental where it is cheap: the counts probe skips unchanged folders (every
  provider), and Gmail asks metadata only for messages it does not hold yet — the read state of the
  rest comes from one list of the folder's newest unread ids. Graph and IMAP read only what changed
  when the counts moved or the list is old ([S-2687], [S-2689]).
- **[S-2624]** A mail change waits in the queue ([S-2610]); the first attempt of a change at the head
  answers the menu click (refused → the header warning), later outcomes reach the header.
- **[S-2630]** Calendar: a shelf per account with its calendar list, every synced calendar's window
  of events (id, subject, start, end, all-day, location, organizer, web link; at most 5000, nearest
  the fetch kept) and birthdays.
- **[S-2631]** A calendar is held from local midnight a year before today to local midnight after a
  year ahead (`CalendarSync.Window`), so every layout — month, week, day, agenda, a year — reads it
  without asking. The weeks around today (7 back, 42 ahead) are refreshed every 5 minutes, the whole
  window every 6 hours (and on Refresh); a near refresh replaces exactly the events it covers (and
  any it returns by id), keeps the rest and widens the window; one that does not touch the held
  window starts it again. A request inside the window is answered from the shelf, whatever it holds;
  a range outside it (paged more than a year away) is fetched on demand and held in memory only.
  Calendar lists are refreshed every 6 hours when the menu asks, birthdays daily. A
  calendar whose provider reports changes ([S-2684]) is instead refreshed every 5 minutes as one
  round over the whole window; one never synced still draws the weeks around today first.
- **[S-2632]** A calendar shelf on load: calendars need an id (once, at most 200), colours are
  normalised; a span needs a non-empty window and appears once per calendar; events need an id,
  appear once, and an end before the start becomes the start; birthdays need a name and a real month
  and day.
- **[S-2640]** Contacts: a shelf per address book with up to 1000 people (the most the widget asks
  for, [S-583]): id, name, email, phone, job title, company, and ([S-21660]) their other addresses and
  numbers. No photos: the widget draws initials
  ([S-586]). Refreshed every 15 minutes, by its changes where the provider reports them ([S-2685]).
- **[S-2641]** A contacts shelf on load: people need an id and a name, appear once, stop at 1000.
- **[S-21660]** **Every way to reach a person is kept** (`Contact.OtherEmails`, `OtherPhones`): what the address book gives beside the
  first address and the first number, in its order, none twice, eight of each at most. Before, all of them were asked for
  and one of each was kept. Tests `ContactsAndBirthdaysTests.S21660_`.
- **[S-2650]** Tasks: a shelf per account with its lists, the tasks of every list a widget reads (at
  most 400 a list, 50 lists) and the queue. One sync per account reads the lists, then each wanted
  list in turn, at the fastest refresh any of its widgets asks for (30–600 s); a list that fails
  while others answer keeps its stored copy. Every widget on the account — a list and Today — shares
  the account's tasks and pending changes. Each list is read by its changes ([S-2686]).
- **[S-2651]** A task shelf on load: lists need an id (once, at most 50) and keep whether they are
  To Do's own ([S-614]); held lists need an id and appear once (never Today); tasks need an id,
  appear once per list, stop at 400, and a completion date ([S-612]) is kept only on a finished task
  and only when it reads as a date; the queue keeps task and list changes with a list, and a rename,
  list rename or add with a title.
- **[S-2652]** The lists a sync reads: each list a widget shows (an empty id is the default list),
  every list once Today is shown (Today is built from all of them, [S-596]); finished tasks only for
  a list a widget shows them for, so finished ones cannot push open ones past the bound.
- **[S-2653]** A task change waits in the queue ([S-2610]) with its optimistic edit on screen; a
  restored queue is shown again on start. An added task keeps its temporary row (pinned at the
  bottom, [S-599]) until the provider confirms it.
- **[S-2691]** One sync engine (`Themia.Core/Sync/SyncEngine.cs`, tested in `SyncEngineTests`) under every host sync:
  a table of entries (`SyncEntries`: a `SyncEntry` each, its `SyncSchedule`, whether a widget reads it, whether the user
  asked), a minute's tick on the shared ticker while it holds any, the due wanted entries run through the owner's fetch
  (single-flight; a Refresh while one is out runs once more after it), the network back and the user's Refresh as above,
  and one line in the log per change of an entry's state, never one per attempt. A run's outcome is the one vocabulary
  (`SyncRun`: a `FetchStatus`, a line for the log, the provider's "not before"); a typed account failure is its outcome,
  anything else is logged as a bug and backs off. The clock is handed in. Disposing the owner cancels every run in flight
  (the token reaches the provider's request), ends each of them there and then (their waiters are released inside the
  dispose, whether or not the fetch hears its token, with no timer, thread or fetch to wait for) and drops what they
  bring back; an entry let go mid-run (its account left)
  is abandoned the same way. The owner maps what came back onto its entry; the engine never decides what an entry holds.
- **[S-2692]** One drain of a write-back queue (`WriteDrain`, tested in `WriteDrainTests`) for mail and tasks: the
  queue's rules as [S-2610] and [S-2611], one send at a time, head first, until it is empty or the head must wait; a
  typed failure kept or taken back by `WriteQueue.Classify`, anything else kept and logged; the first attempt of a change
  at the head answers whoever queued it ([S-2624]), one queued behind answers at once; an owner that cannot send (its
  account needs signing in) sends nothing; the owner's cancellation stops it with its queue kept.
- **[S-2693]** A shelf is read off the UI thread (`SyncVault.LoadAsync`: the disk read, the unsealing and the parse
  on the thread pool; a vault that persists nothing answers at once). Until an owner's shelf lands nothing of it is
  asked, sent or saved over it (a save then would replace the stored copy with an empty one), a widget's own ask (a
  calendar's first draw, a menu's list) waits for it, and a Refresh made meanwhile still goes when it lands. Changes
  queued while it was read stay behind the stored queue.
- **[S-2694]** One HTTP send under the web's and the accounts' requests (`Services/Net/HttpCore.cs`): the scheme
  check, the hand-followed redirects ([S-519], [S-966]), the body cap (4 MB for the web, 16 MB for accounts), the
  `Retry-After` and one classifier of transport failures; `WebFetch` and `AccountHttp` are its two policies (deadline,
  cap, clients). A throttled web answer keeps its `Retry-After` as the answer's `RetryAt` ([S-518]), and the web
  answers' schedule waits for it as the accounts' do.
- **Incremental sync.** Owning files: `Themia.Core/Sync/{DeltaSync,DeltaMerge}.cs`,
  `Core/Office/DavDelta.cs`, `Core/Mail/ImapDelta.cs`, `Services/Office/AccountOfficeSource.Delta.cs`,
  `AccountService.GetDeltaAsync`, `MailService.FetchGraphAsync`, `ImapMailClient.SyncAsync`,
  `AccountTaskRemote.SyncListAsync`. Tests: `IncrementalSyncTests` (`S268x_`), `DeltaFallbackTests` (`S2690_`).

  | Provider | Calendar (window) | Contacts | Mail (newest N a folder) | Tasks (a list) |
  |---|---|---|---|---|
  | Microsoft | `calendarView/delta` for the default calendar; a chosen calendar: full ([S-2631]) | default folder `contacts/delta` (book under 1000) | `messages/delta` per folder, bounded to the oldest held date | `tasks/delta` |
  | Google | events `syncToken` | People `syncToken` (book under 1000) | incremental metadata ([S-2623]), no history API | `updatedMin` |
  | CalDAV / CardDAV | `getctag` / `sync-token`, then `sync-collection` or an etag listing, then a multiget | same | — | — |
  | IMAP | — | — | CONDSTORE gate; flags of held UIDs + arrivals since UIDNEXT | — |

  Birthdays (daily), calendar lists (6 h), outside-window pages and a chosen Graph calendar are full reads.
- **[S-2680]** A provider's change cursor (`SyncCursor`: kind, value, scope, `Since` the full fetch
  the chain grew from, `At` its last move; DAV adds the sync-token and each resource's href, etag and
  item ids; IMAP the folder's UIDVALIDITY, UIDNEXT, EXISTS and HIGHESTMODSEQ) is kept in the owner's
  shelf beside what it describes — a calendar's span, a contacts book, a mail folder, a task list —
  and sealed with it ([S-2602]). It has its own format version. A read that did not reach its last
  page (the bound, the page ceiling, a next page on another host) leaves no cursor.
- **[S-2681]** On load a cursor of another format or kind, over its bounds, without the parts its
  kind needs, or (Graph) not an https address on `graph.microsoft.com` is dropped and counted with
  the shelf's other drops ([S-2605]); its data stays. A cursor is used only for its kind and scope (a
  calendar's window, a folder and its count, a list and whether finished tasks are held). Missing,
  of another scope, stale ([S-2682]) or refused by the provider (410 Gone; a 400 naming the token,
  as Google People's "Sync token is expired") means a full read within the bounds at once, which
  starts a new cursor; a refusal is logged once at Info, a scope change or the daily resync at Debug.
  A refusal is never the account's failure. Any other refusal of the change request itself is
  [S-2690]'s.
- **[S-2682]** However well deltas go, everything is read in full again once its chain is a day old
  (`SyncCursors.ResyncAfter`), as a safety net for a change a provider never reported; a chain
  started in the future (the clock moved back) is stale too. A day because the calendar window moves
  on at local midnight anyway (its scope changes) and every provider's token outlives it.
- **[S-2683]** Change pages are read through `DeltaPages` (the trust boundary): Graph `value` /
  `@removed` / `@odata.nextLink` / `@odata.deltaLink`, Google `items` or `connections` with a
  cancelled event, a `metadata.deleted` person or a deleted or hidden task read as removed, and
  `nextSyncToken`. A body that is not a JSON object is a bad answer; non-object items and removals
  without an id are skipped; a cursor beside a next page is not the end of the round.
- **[S-2684]** Calendar: a changed event replaces the one held under its id when it still overlaps
  the window and leaves when it moved out; a removed or cancelled one leaves; a bare change notice is
  read again first ([S-3610]); the window stays and
  both refresh stamps move on; at most 5000 events, and a window at the bound keeps no cursor.
- **[S-2685]** Contacts: changes upserted by id, removals out, name order, at most 1000; a book at
  the bound keeps no cursor, so a book larger than the widget can show is read in full each time.
  Graph lists the first 1000 by name as before and, when that is the whole book, starts the default
  folder's delta round, whose answer is what is held.
- **[S-2686]** Tasks: a changed task keeps its place, a new one joins at the end, a removed, deleted
  or hidden one leaves, and one finished elsewhere leaves a list held without finished tasks (and
  comes back reopened); at most 400, a list at the bound keeps no cursor. Graph reads every list as a
  delta round (one path: from the start, or from its link) unless the list refused it ([S-2690]); Google reads the list in full with an
  `updatedMin` cursor five minutes before the request, then the tasks updated since (finished, hidden
  and deleted ones included). Queued changes still win on screen ([S-2653]): they are laid over what
  is held, never folded into it.
- **[S-2687]** Mail (Graph): the folder's delta is folded into the newest N (upsert, removals out,
  newest first, cut to N); a list left shorter than the folder could fill (its total from the probe)
  is read in full. In full, the newest N are listed and a delta round bounded to their oldest date
  (none when the folder holds fewer than N) starts the cursor. A change to a message older than the
  list does not push in. Queued and confirmed changes stay on top as before ([S-2622]).
- **[S-2688]** CalDAV / CardDAV: the collection's `getctag` (else its `sync-token`) unchanged means
  nothing is read. Changed: an RFC 6578 `sync-collection` from the stored token where both sides have
  one (a refused token — 400, 403, 409, 410, 412, 507 — falls back), else an etag listing over the
  window compared with the held etags; only new or changed resources are read, by multiget, a hundred
  at a time; a resource listed as gone or not returned takes its items with it, unless another
  resource yields the same id. A card without a UID is named by its href.
- **[S-2689]** IMAP: in one session, EXAMINE (with CONDSTORE where the server offers it) gives
  UIDVALIDITY, UIDNEXT, EXISTS and HIGHESTMODSEQ. No mark or another UIDVALIDITY (the UIDs held now
  name other messages) is the newest N in full; with CONDSTORE the same HIGHESTMODSEQ, UIDNEXT and
  EXISTS read nothing; otherwise the flags of the held UIDs are fetched (one that does not answer was
  expunged) and only messages at or above the stored UIDNEXT (newest N of them) are fetched whole. A
  removal that leaves the list short is read in full. QRESYNC is not used: the flag fetch of at most
  50 UIDs already finds expunges.
- **[S-2690]** A change request (Graph delta, Google sync token or `updatedMin`) refused as a request
  — 400 without naming the token, 405 or 501; Graph answers a To Do list's `tasks/delta` with a bare
  400 "Invalid request" for some lists — is not a skipped list, calendar, book or folder: it is read
  the plain way at once (as before incremental sync: `tasks?$top=100`, `calendarView`, the contacts
  listing, the newest N messages), with no cursor, and remembered for the session per account and
  thing (`DeltaFallback`), so the next cycles go straight to the plain read; logged once at Info. A
  failure of the plain read is an error as any other; 401, 403, 404, 429 and 5xx on a delta are not
  refusals. DAV keeps its own fallbacks ([S-2688]); IMAP has no HTTP refusal.
- **[S-2660]** Feeds, quotes and weather keep their documents ([S-1300], [S-729]: same validation,
  same ages) in the sealed `web` shelves of the store, no longer as plain `network_cache.json` /
  `weather_cache.json` files.
- **[S-2661]** Rss: `FeedSync` (`AppServices.Feeds`, a widget reads it through `IWidgetHost.Feeds`) keeps every feed of every Rss widget fresh on
  the shortest refresh any widget asks for, wakes with the network and goes now on Refresh; the
  widget draws what is held, hears the updates and asks nothing on attach (a feed address never
  fetched yet is the exception). The kit header's ring shows only while a fetch for one of its feeds
  is out ([S-7064]).
- **[S-2662]** A restored answer (feed, quote, weather) is fresh for its real age: a launch within a
  widget's refresh interval of the last fetch asks nothing; its Refresh line says its saved age
  until a fetch replaces it ([S-7042]). The caches are restored before the web syncs start,
  and the syncs start only in the app (after the request guard reads the user's choice), never in a
  debug render.
- **[S-2663]** WeatherNow, WeatherForecast and Stocks: `WebSync` (`AppServices.WebSync`) keeps every
  reading, forecast and quote of every such widget in every view fresh (`SyncInterests.Weather`,
  `.Quotes`; a widget with no place or no usable symbol asks nothing), on the shortest refresh any
  widget on the same answer asks for (weather 5–240 min, quotes 1–120 min), backing off on the
  shared `Backoff`, waking with the network and going now on Refresh. Feeds and these share one
  scheduler (`AnswerSync`). The widget asks the sync for the answer of its own config
  (`WeatherInterests.For`, or the stock config's `Interest()`: the same rule), draws what is held, hears `WebSync.Updated`, and its tick only
  redraws (day labels); it never fetches. Offline or failing, the last answer stays, with the kit
  header's problem glyph saying the failure and when the answer is from ([S-2612], [S-7042]). The quote and weather caches
  are unchanged.
- **[S-2664]** Calendar: a stored copy the last sync could not improve on says when it is from by the kit's one stale
  rule ([S-7042], [S-3651]): the title bar's problem glyph, one line per account and problem in the kit's words ("Work:
  No network · updated 10:42", `KitFreshness`, folded and stamped with the oldest stored copy among them; nothing
  stored adds no stamp), and the card menu's Refresh line with the age.
- **[S-2665]** At start, after the accounts are loaded, shelves (and set-aside copies) of no account
  that exists are deleted (`SyncVault.Sweep`, a crash between a sign-out and its purge, [S-2607]):
  the vault hashes every existing account with every account kind and the web owners, and any
  `<kind>-<hash>.shelf[.corrupt]` beyond those names goes; the key, temp files and anything not named
  like a shelf are never touched. Through the write queue, owners read when it runs. One log line
  with counts per kind, no owner. The two web shelves are shared caches of every widget of their
  kind (bounded, aged out on load), not one per widget, so they are never swept.
- **[S-2666]** No sweep unless the account list loaded whole (`ShelfSweep.MayRun`): no accounts file
  (perhaps unreachable, not gone), a file set aside as unreadable or damaged, a read-only store, or
  a load that repaired the file (a dropped damaged account is not a signed-out one) sweeps nothing.

## Next event (NEXT-MEETING)

The widget is the module `meeting` (`src/Widgets/Themia.Widget.Meeting/`, its `SPEC.md`: the
config, its card, the hover link, the page; the old Next meeting was replaced by it, [S-16964], and the list of meetings went into the Day, [S-22915]). What it shares stays here: the SDK's rules it is drawn
by. Owning files: `Themia.Sdk/Widgets/NextMeetingRules.cs`, `Themia.Sdk/Office/MeetingLinks.cs`;
tests `DeskInfoWidgetsTests` (Core).

- **[S-4821]** Which event (`NextMeetingRules.Pick`): the timed events not declined (Graph's
  `responseStatus`, Google's attendee marked `self`; CalDAV cannot say) that have not ended. One
  under way shows until it ends, unless the next starts within 5 minutes; of several under way the
  one that began last; of several starting together the one with a join link, then the shorter,
  then by title. Nothing: "Nothing coming up". A minute tick re-picks from what is in hand.
- **[S-23350]** An event's **notes** (`EventNotes`, `CalendarEvent.Notes`): what its organiser wrote (Graph `bodyPreview`, its first 255 characters; Google `description`; iCalendar `DESCRIPTION`)
  as plain text, a line a line, at most 600 characters to a whole word. Left out is what a meeting service adds, since Join says it: the part Teams and Google Meet
  put between their lines of signs, in any language, a Zoom or Webex invitation from its first sentence on, a line of nothing but the meeting's link, its number or its code. The
  offline shelf keeps them (`CalendarShelf` 3: an older one is fetched again). Tests `EventNotesTests`.
- **[S-4822]** The join link (`MeetingLinks`) is read when the event is: the provider's own field
  first (Graph `onlineMeeting.joinUrl`, then `onlineMeetingUrl`; Google `hangoutLink`, then a
  `conferenceData` video entry point; iCalendar `X-MICROSOFT-SKYPETEAMSMEETINGURL`,
  `X-GOOGLE-CONFERENCE`), else the first link to a meeting service in the location, then the body
  (Graph `bodyPreview`, Google `description`, iCalendar `DESCRIPTION`): a Teams `meetup-join` or
  `teams.live.com/meet`, a Zoom `/j/` `/w/` `/my/` (zoom.us, zoomgov.com), a Meet room, a Webex
  meeting, or `msteams:` / `zoommtg:`. Any other link in free text is not a join link. Outlook Safe
  Links are unwrapped, trailing punctuation and `&amp;` undone. Only https, http, `msteams:` and
  `zoommtg:` with no user info, whitespace or control character, at most 2048 characters, pass
  `IsLaunchable`; the store drops anything else, and `ShellLauncher.OpenMeetingLink` re-applies
  the gate before the default handler opens it.
- **[S-4823]** When, in words: "Now · ends 10:30" under way; "in 12 min." within the hour; else
  "Today, 14:00", "Tomorrow, 09:00", "Mon, Oct 19, 09:00". Times on the regional clock ([S-3773]).

## Air quality, rain and exchange rates (ONLINE-2)

Three online widgets on free, unauthenticated services, fetched only by the background web sync ([S-2663]); a widget
draws what the sync holds and never fetches. Each is a module (`src/Widgets/Themia.Widget.AirQuality/`,
`.RainNextHour/`, `.ExchangeRates/`) with its config, view, ladder, words, settings and tags; this section keeps what
they share. SDK: `Widgets/AirQuality.cs`, `Widgets/RainNowcast.cs`, `Widgets/ExchangeRates.cs` (wire parsers and
rules), `Sync/WebInterests.cs`, `OnlineParts` (an answer as the kit's stale rule reads it, Sdk.WinUI). Core:
`Storage/OnlineCacheStore.cs`. App: `Services/Web/OnlineService.cs`, `WebSync` (behind `IWidgetHost.Weather` and
`.Rates`). Strings: the source line in `Locales/online`, the rest in each module. Tests `OnlineWidgetsTests`
(`S51xx_`), the side-by-side ones in the module test host (`OnlineFamilyTests`).

Air quality (`AirQuality`, 128):

- [S-5100], [S-5101], [S-5103], [S-5104], [S-5105], [S-5106], [S-5108]: with the Air quality widget in its module's `SPEC.md` (`src/Widgets/Themia.Widget.AirQuality/`).
- **[S-5102]** open-meteo's air-quality API (`air-quality-api.open-meteo.com/v1/air-quality`,
  `current=european_aqi,us_aqi,pm2_5,pm10,ozone,uv_index` and the six pollen fields, unix time).
  `AirQualityWire.Parse`: not JSON, not an object, an error document, or no timed `current` block is
  rejected; neither index is Empty; each figure null, a string or out of its physical range is
  dropped alone (never 0). A pollen field carried as null means "no pollen forecast here" and is
  told apart from 0 grains. Free for non-commercial use; the page credits CAMS and Open-Meteo.

Rain next hour (`RainNextHour`, 129):

- [S-5120], [S-5121], [S-5127]: moved with the Rain next hour widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.RainNextHour/`).
- **[S-5122]** open-meteo's forecast API with `minutely_15=precipitation&past_minutely_15=1&forecast_minutely_15=9`
  and `hourly=precipitation_probability` for three hours, unix time. A 15-minute value is the sum of
  the quarter hour **ending** at its stamp. `RainWire.Parse`: no `minutely_15` block with `time` and
  `precipitation` arrays is rejected; steps with a bad stamp or amount are dropped one by one (time
  order, a repeated stamp once); none left is Empty; the hourly chances are an extra. Outside Central
  Europe and North America open-meteo interpolates the 15-minute series from hourly data. Snow counts
  as precipitation.
- **[S-5123]** Under 0.1 mm in a quarter hour is a trace, not rain. Intensity from the hourly rate
  (4× the step): light under 2.5 mm/h, moderate under 7.6, heavy above.
- **[S-5124]** `RainRules.Outlook(now)`: the window is the quarter under way and the next ones, eight
  in all: dry throughout, wet throughout, or a change, its minutes counted to the start of the first changed
  quarter, rounded to 15 and never below 15. Fewer than four quarters ahead (a nowcast kept too long
  offline) says nothing, never "dry". With it the window's total, the hour's chance, and whether the quarter after
  the window is known to be dry (`DryAfter`): rain that reaches the window's end ends there. How it is said is the
  card's ([S-21201]).

Exchange rates (`ExchangeRates`, 130):

- [S-5140], [S-5143], [S-5144], [S-5146], [S-5147], [S-5148], [S-6167], [S-6168]: moved with the Exchange rates widget into its module's `SPEC.md`, now the Stocks widget's showing an exchange rate (`src/Widgets/Themia.Widget.Stock/`, [S-17700]; its 90 days its graph).
- **[S-5141]** One document for every pair: `eurofxref-hist-90d.xml` (about 70 KB, the last 90 days,
  newest first; the daily file is the same shape). `EcbWire.Parse`: XML with DTDs prohibited and no
  resolver, at most 320 KB; no dated `Cube` is rejected; a bad date, a rate that is not a positive
  number or a code that is not three capitals is dropped, the rest of its day kept; nothing left is
  Empty. ECB terms: free reuse with the source named (the menu's note and the header tooltip do).
- **[S-5142]** The currencies offered are the ECB's 29 plus the euro (`ExchangeRules.Published`). The lev went with 2026: Bulgaria pays in euros, and the
  bank publishes no rate for it any more, so a Bulgarian region's currency is the euro.
- **[S-24511]** **A currency is found by what one types for it** (owner, 2026-12-26: "the currency search currently does not work properly"; `Currencies`, pure, no
  request): its code, its sign ("€", "Fr", "zł"), its name or a country that pays in it, in the user's language and in English, in any case and without
  accents. What is found stands in this order: the code or sign itself, a code that starts so, a name, a country, a part of a name; alike ones by how much they are
  traded (dollar: USD, CAD, AUD). A row says name and code, "Swiss Franc — CHF". What the bank publishes no rate for (gold, a coin, the ruble) is not found here;
  gold and coins are a stock's symbols. (Tests `CurrenciesTests.S24511_`.)
- **[S-24512]** The currencies' names and countries are texts in all 40 languages (area `currencies`, from the Unicode CLDR); the countries are only searched, never shown.
- **[S-24513]** **A whole pair may be typed** where a pair is asked for: "eur/chf", "eurchf", "eur chf", "EURCHF=X", "euro franken". It is offered, then the same the other
  way round; with the second half still to come ("eur/", "eur/c") what may follow. In a stock's symbol search a pair said by its codes or signs stands first, with no
  service asked for it. (Tests `CurrenciesTests.S24513_`.)
- **[S-24897]** **A metal is found by its code** (`Metals`, issue 116): XAU, XAG, XPT or XPD, alone or against a currency ("XAU/USD", "xauusd"), offers the metal's future first,
  named with its currency ("Gold (USD)"). Yahoo has no price under the code itself, so the text as typed is not offered. (Tests `MetalsTests`, `StockMenuTests.S1307_issue_116_`.)
- **[S-24514]** **Picking one side's currency on the other side turns the pair round** (`ExchangePairs.SetBase`, `SetQuote`): of CHF to USD the base picked as USD is USD to
  CHF. An unset price stays the default for its base ([S-5143]). (Test `CurrenciesTests.S24514_`.)
- **[S-24521]** **The quick picks of currencies** ([S-24520]): the most used ones for one currency, the region's own first; for a rate's base twelve common pairs
  ("USD/CHF"), those with the region's currency first and its rates against the euro, the dollar and the pound always among them; a pair picked sets both sides.
  (Tests `QuickTilesTests.S24521_`.)
- **[S-24522]** **The quick picks of the symbol search** are data (`QuickSymbol`): NVIDIA, Apple, Microsoft, Alphabet, Amazon, Meta, Tesla, Nestlé, ASML and SAP on their home exchanges, the
  S&P 500 and Bitcoin. A pick stores what the search would have. The stock widget and a stock's desktop icon show the same. (Test `QuickTilesTests.S24522_`.)
- **[S-5145]** Every pair is a cross rate through the euro (quote per euro ÷ base per euro); the change
  is against the newest earlier day holding both; a currency missing on the latest day is "Not
  published". Rates print four decimals under 10, three under 100, two above, locale digits.

Shared:

- **[S-5160]** The header follows the kit's one stale rule as weather does ([S-2612], [S-7042]): the
  problem glyph while the answer on screen is one the last attempt could not improve on, the age on
  the Refresh line of the widget's menu ([S-730]); the source is named on its menu (a note).
- **[S-5161]** The last answers survive a restart in their own sealed web shelf (`web:online-cache`,
  never swept, [S-2665]): each reply as the service sent it, parsed again through the same parser on
  restore, so a stored copy is never trusted more than a fresh one. Newest 16 per source; not
  restored beyond 2 days (air), 6 hours (rain) or 10 days (rates); another schema version is refused whole.

Needs a live pass: the three widgets against the real services (a place in and outside Europe for
the index and pollen, a rainy hour, an ECB publication day and a weekend), offline with a restored
shelf, and the Windows region read (`GetUserDefaultGeoName`) in the packaged build.

## Weather graphs (WEATHER-GRAPHS)

*The seven weather graphs are their weather metrics' graphs (owner, 2026-11-21: "the wind graph is somewhat similar to
the Wind widget that shows a trendline. i think it would be good if we merge all the different graph types into the
general metric widget", [S-14713]): what is left here is the hourly answers they draw from.* SDK:
`Widgets/WeatherHours.cs` (the hourly answers and their parsers), `Samples/SampleHours.cs`, `Sync/WebInterests.cs`
(`HoursInterest`, `AirHoursInterest`); Sdk.WinUI: `IWeatherAnswers.Hours`/`.AirHours`. Core:
`Storage/OnlineCacheStore.cs`, `Sync/SyncInterests.cs`. App: `Services/Web/OnlineService.cs`, `WebSync`. Tests
`WeatherGraphsTests` (`S127xx_`).

- **[S-12700]** The hourly answer (the weather metrics' hours, [S-14603]): open-meteo's forecast API with
  `hourly=weather_code,temperature_2m,apparent_temperature,precipitation,precipitation_probability,uv_index,wind_speed_10m,wind_gusts_10m,wind_direction_10m,relative_humidity_2m,pressure_msl`,
  `past_hours=1&forecast_hours=49`, `daily=sunrise,sunset&forecast_days=3`, always °C, km/h and mm, unix time.
  `WeatherHoursWire.Parse`: not JSON, an error document or no `hourly` block with a `time` array is rejected; an hour
  with a bad stamp is dropped, a figure null, a string or out of its physical range is null alone (a gap, never 0); time
  order, a repeated stamp once; no hour is Empty; the daylight is an extra (a sunrise before its sunset, under a day apart).
  A precipitation sum is the hour **ending** at its stamp, the rest are instants; the metrics draw every value at its stamp.
- **[S-12701]** The air's hourly answer (the air metrics' hours): the air-quality API with `hourly=european_aqi,us_aqi,pm2_5,pm10,ozone,nitrogen_dioxide`,
  `past_hours=1&forecast_hours=97` (four days; CAMS forecasts five). `WeatherHoursWire.ParseAir`: the same rules; an hour
  with no figure at all is dropped.
- **[S-12702]** One want per place (`HoursInterest`, `AirHoursInterest`: the place and the cadence, never the window, the
  unit or the look), so every metric at a place shares one request and a change of span or unit refetches nothing; the
  weather's cadence ([S-3780]), the air's never faster than hourly ([S-5101]). Synced by `WebSync` like the other answers
  ([S-2663]), kept on the online shelf ([S-5161]: `OnlineSource.Hours`/`AirHours`, a day at most).
- **[S-12709]** Samples ([S-11850]): `SampleHours` agrees with the sample day ([S-2052]): each day's low and high, the
  2.6 mm shower from eleven, 9 °C and 14 km/h from the south-west now, the place's sunrise and sunset; four days of air
  agreeing with the index of 25. The ready-made group **Weather graphs** stacks the temperature, the precipitation and
  the UV index, each drawing Line (320 × 168 each), under its Header ([S-14713]).

Needs a live pass: the metrics' graphs against the real services (a place in and outside Europe for the air's scales, a
rainy and a windy day), offline with a restored shelf, a midnight and a daylight-saving change inside the span.
