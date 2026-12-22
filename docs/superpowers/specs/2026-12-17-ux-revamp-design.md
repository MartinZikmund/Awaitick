# Awaitick UX revamp

Date: 2026-12-17. Status: approved by Martin 2026-12-17.

## Why

Martin's words: the design "is not ideal and not immersive enough", "the customization feels a bit clunky and editing is a bit overwhelming". Awaitick is for people looking forward to something, so it should feel like the event, not like a settings page.

What is wrong today:

- Every event is an equal tile with the same weight, seconds included. Thin digits get lost on the photos.
- Add, Settings and Pro are small icons in the bottom corner.
- The editor lists about 11 settings as settings cards next to a small preview.
- When a countdown reaches zero, the numbers turn into one line of plain text.

## Goals

1. The event fills the screen, on every screen size.
2. Changing an event happens on the event itself, one small choice at a time.
3. Events can look different from each other: layout, font, photo, movement.
4. Reaching zero feels like a celebration.
5. Nobody's existing events are lost or look rearranged after the update.
6. Everything works in light, dark and high contrast themes, with keyboard and screen reader.

## Not in this PR

- Using your own font file (#511), widgets, sync, iCal import (#509), the Uno 7 upgrade (#503).
- Changes to what notifications, live tiles or repeating events do.

It would be a failure if: the app looks great with Christmas and unreadable with someone's own bright photo; fixing the time of an event takes more steps than today; or a phone gets warm showing a countdown.

## Approaches considered

| | Trade-off | |
| :-- | :-- | :-- |
| **Stage + editing on the photo** | Most immersive, holds up at every size; most custom work, needs care for accessibility | **Picked by Martin** |
| Poster wall + side panel | Best overview, simplest to build; still a grid of tiles and still a bit like settings | |
| Full-width bands + step by step | Nice on phones; crops photos on wide windows, slow for small edits | |

## Screens

![Home](2026-12-17-ux-revamp/home.jpg)

### Home

One page with two modes. There is no separate page for an opened event.

- One event always fills the window: photo, countdown in the event's layout and font, name, date, repeat summary.
- **Previews mode** (how the app opens): all events wait in a strip along the bottom, each with its photo, days left and name; the one being shown is highlighted. About three are visible at once on a phone. In short windows the strip runs down the right side.
- **Dots mode**: the strip shrinks to dots, so the event gets the space. The event's own buttons appear: Edit, Share, Delete, Full screen (only where full screen works, which is Windows today).
- **New event** (with text), **All events**, **Sort** and **Settings** are at the top right in both modes. On narrow screens Sort is only on the All events page. Users without Pro also get a Get Pro entry there.

![Previews mode at all sizes](2026-12-17-ux-revamp/sizes-home.jpg)

![Dots mode at all sizes](2026-12-17-ux-revamp/sizes-dots.jpg)

| What happens | Result |
| :-- | :-- |
| Tap the countdown in previews mode | Dots mode |
| Tap the dots | Previews mode |
| Rest the mouse or pen on the dots for half a second | Previews mode, same as a tap. Passing over them does nothing, and it takes a real movement: dots appearing under a still pointer do not count. Touch has no hover |
| Nothing for 8 seconds in previews mode | Everything but the event fades out, and the page is in dots mode |
| Nothing for 3 seconds in dots mode, or a tap on the countdown | Everything but the event fades out |
| Any pointer move (more than a pixel or two of jitter), tap, swipe or key while faded | Buttons and dots come back; that tap does nothing else |
| Escape or system back | Leaves full screen, then goes to previews mode, then does what the platform does |

![On a phone](2026-12-17-ux-revamp/phone.jpg)

**Moving between events**

- Swipe to the next or previous event in the current order, in both modes. It loops: after the last event comes the first.
- Swiping follows the direction of the previews and dots: left and right when they are at the bottom, up and down when they are on the right side.
- Arrow keys do the same, in all four directions. Selecting a preview jumps to it.
- The dots are one button that brings the previews back, not one tiny target per event. With many events only some dots show at a time.
- The system's own edge-swipe back gesture wins over swiping events.

**Other rules**

- Nothing fades while a button, preview or menu has keyboard or screen reader focus, or while a menu, dialog or drag is open.
- The app opens on the first event in the current order, in previews mode. A notification or tile opens its event in dots mode. Coming back from another page keeps the event and the mode.
- Right click / long press keeps today's menu: edit, share, duplicate, delete.

### No events yet

![No events yet](2026-12-17-ux-revamp/empty.jpg)

- Same shape as the normal home page, so nothing jumps when the first event is added: a full-size photo, "What are you looking forward to?", one short line, and a large **Add your first event** button.
- Where the previews would be there are ideas: Birthday, A trip, then the next few general and religious holidays from the presets, soonest first, with their real days left. The photo is the one of the soonest holiday, so it changes with the season.
- Picking an idea opens the editor with it filled in. Birthday and A trip have no date yet, so the editor opens on **When**; Birthday repeats every year for Pro users, like the presets. Cancel comes back here.
- Only Settings is at the top. Nothing fades, and the ideas do not turn into dots.
- People see this after onboarding on the very first launch, instead of landing in an empty editor as today, and again whenever the last event is deleted.
- While events load, show only the app background, never this page (#408).

![No events yet at all sizes](2026-12-17-ux-revamp/sizes-empty.jpg)

### One event

- No previews, no dots, no swiping, and no All events or Sort buttons. The event has the page to itself, with New event, Settings and its own buttons.
- Buttons fade after 3 seconds or a tap, and come back the same way as in dots mode.
- Previews appear as soon as there is a second event. Deleting back to one removes them.

### All events

- A grid of all events in the current order, each with days, hours and minutes left, ticking live. Tiles grow on large screens so a few events do not look lost (the mockup does not show this yet). Selecting one shows it on the home page.
- This is where phones sort and rearrange.

### Sorting

| Sort | Directions |
| :-- | :-- |
| Date (default) | Soonest first (default), Latest first |
| Name | A to Z, Z to A (by the current language's rules) |
| My order | none |

- Dragging an event in the strip or the grid rearranges it. Dragging while sorted by date or name switches to My order, starting from what is on screen.
- Without dragging: the event's menu has **Move earlier** and **Move later**.
- New events go to the end of My order. My order is remembered while another sort is in use.
- The choice is remembered between launches.
- In date order, events that are over go last in both directions, so the app never greets people with last spring's concert. "Over" means a one-off event more than 24 hours past its time. Repeating events are never over; a series that has ended follows the one-off rule from its last date.

### Editing on the photo

![Editing](2026-12-17-ux-revamp/edit.jpg)

- Same full-size event. The name is edited in place; selecting the date opens **When**.
- A small bar holds four buttons. One panel is open at a time, and the countdown stays visible next to it:

| Panel | Holds |
| :-- | :-- |
| **When** | Quick picks (tomorrow, in a week, in a month), date, time, repeat with its summary and next dates, custom repeat dialog, moving dates |
| **Style** | Layout, font, text colour |
| **Photo** | Built-in photos, your own photo (Pro, as today), background colour, movement; under "More": photo strength and position |
| **Party** | Celebration text, how long it shows (repeating events), effect, **Try it** |

- **Done** saves, **Cancel** discards. Leaving with unsaved changes asks first.
- Everything the current editor can do stays possible, including all repeat options from #510.
- Photo and colour still work together: the colour lies behind the photo and shows through when the photo strength is below 100%, or on its own when there is no photo. With no colour set, the app background shows through, as today.
- Dragging the photo moves it up and down; the slider under "More" does the same without dragging.

### Celebration

- When an event reaches zero: its message large on its photo, and for repeating events "Celebrating until …, then counting down again".
- A one-off event celebrates for 24 hours. After that its message stays until the event is deleted, as today, with a quiet "3 days ago" under it and no effect. The last date of a series that has ended works the same way.
- Effects per event: Confetti (default), Fireworks, Snow, Nothing. While an event celebrates, the effect plays for about 10 seconds when the event is shown, and again from a **Celebrate again** button (a tap already switches modes).
- If the app is open at zero, the change happens live.

### The other pages

Martin, 2026-12-17: "Make sure all the other areas of the app are properly redesigned and overhauled", then approved the mockup below.

![The other pages](2026-12-17-ux-revamp/other-pages.jpg)

**New event**

- First a wide **Your own event** tile ("Start with a name and a date"), then **Birthday** and **A trip**.
- Then **Coming up**: every preset as a photo tile with its real days left, soonest first, with a filter: All, Holidays, National days.
- Picking anything opens the editor on the photo, filled in. The free limit of 3 events stays.

**First start** (three steps, full-size photos, dots, Skip on the first two)

1. "Good things are coming." / "Awaitick counts down to everything you're looking forward to." / **Get started**
2. "What's coming up for you?" / "Pick up to three to start with. You can change everything later." Presets as tiles with days left, soonest first; picked ones get a check mark and the photo behind follows the last pick. **Continue** (with the number picked) and "Your own events come right after". At three: "That's three, the free limit", and more cannot be picked.
3. "Shall we tell you when it's time?" / "One notification when an event arrives. Nothing else, promise." **Yes, tell me** asks the system for permission where needed and switches notifications on; **Not now** switches them off (Settings can switch them on later).

- Skip leaves notifications as they are today (on, with permission asked when the first event is saved).
- It ends on the home page: with the picked events, or on the welcome page when none were picked.
- Today's first start lets people add more than three events without Pro; that hole closes.

**Get Pro**

- The event that was showing (or Christmas when there is none) at full size, drawn in a Pro layout. Cards, Rings and Sleeps take turns every 3.5 seconds until one is chosen by hand; no turns when animations are off.
- Beside it: "Awaitick Pro", "More room for good things", and four reasons:

| | |
| :-- | :-- |
| As many events as you like | Free has room for 3 |
| Events that repeat | Birthdays, Christmas, every Friday, even Easter |
| All six layouts | Cards, Rings and Sleeps join in |
| Your own photos | Put your people and places behind the numbers |

- One button, always in view: **Get Pro for {price}** (just "Get Pro" until the price is known), and "One-time purchase. Yours forever."
- After buying: confetti and "Thank you! Awaitick Pro is yours.", then back to where the person came from. With Pro already: the same page says thank you and has no button.
- "No ads" is gone from the page and its texts: the app has no ads.

**Settings**

- At the top a banner to Awaitick Pro on the current event's photo ("Repeating events, all layouts, your own photos" / **See what's inside**); with Pro a quiet thank-you line instead.
- **Look:** Theme as three pictures (System, Light, Dark); Moving backgrounds ("Photos drift slowly behind your countdowns").
- **When it matters:** Notifications ("One when an event arrives"); Keep the screen on ("While Awaitick is open").
- **Awaitick:** Rate Awaitick ("It helps more than you'd think"); Send feedback ("Ideas, bugs, kind words"); Credits and licences ("Photos and fonts by generous people"); the version below.
- Content is at most 760 wide. Debug builds keep their developer tools at the end.

**Credits and licences** (new page): where each photo comes from, and each bundled font with its authors and licence text.

**Pro hint** (when a free user touches a Pro feature): a small live picture of the feature, one sentence, **See Awaitick Pro** and **Not now**. The other dialogs (delete, discard changes, custom repeat, colour, notification permission) keep their job and get checked for wording, themes and high contrast.

Every page here follows the same rules as the rest: all nine sizes, three themes, keyboard and screen reader, English and Czech.

## Layouts

Per event. All six adapt to every screen size.

| Layout | | Free |
| :-- | :-- | :-- |
| Big number (new events) | Days huge on the left; hours, minutes, seconds in one line | yes |
| Classic (existing events) | Centred numbers, close to today's look | yes |
| Photo first | A small label with name and days | yes |
| Cards | Four cards: days, hours, minutes, seconds | Pro |
| Rings | Four rings showing what is left of each unit | Pro |
| Sleeps | "7 sleeps until Christmas" | Pro |

- Martin: some layouts are free, all of them come with Pro.
- Free users can try a Pro layout in the editor and see "Just a preview. Keep it with Pro." with a button. If they press Done without buying, the event keeps its previous layout and the rest of the edit is saved.
- Events that already have a Pro layout keep it when Pro cannot be confirmed, like repeating events.
- Rings do not show progress since the event was added; the app does not know when that was. The days ring is full at 365 days or more.
- Sleeps counts midnights, not 24-hour blocks: an event tomorrow morning is 1 sleep away. On the day itself it says the event is today. Czech wording uses natural phrasing with correct plurals, and Martin checks it.

## Fonts

- Per event, used for the numbers and the name. Small text stays in the app font.
- Six built in: Modern (new events), Thin (existing events, closest to today's digits), Round, Elegant, Handwritten, Digital. All free.
- Fonts ship with the app, so events look the same on every platform. Each needs a licence that allows bundling, digits, and all Czech letters. Attribution goes next to the existing ones.
- Numbers must not wobble as seconds tick, also in fonts without equal-width digits.

## Moving backgrounds

- Per event in Photo: Still, Drift (default), Slow zoom.
- **Settings > Moving backgrounds** turns all of it off for the whole app.
- If the system asks for no animations, backgrounds stay still and celebration effects do not play, whatever the settings say.
- Only the event being shown moves, never the strip or grid, and nothing moves while the window is hidden.

## Themes and readability

- Buttons, panels, menus and pages follow the app theme: light, dark and high contrast, also when it changes while the app runs. Today there is no high contrast set and some colours are fixed (gold Pro icon).
- Text on the photo belongs to the event, not to the app theme. Text colour is Automatic by default, with Light and Dark as manual choices. Automatic picks from what is really behind the text: photo, its strength, and the colour or app background under it.
- A soft shade sits under the text and gets stronger on bright photos. Target contrast: 4.5:1 for small text, 3:1 for large. Every built-in photo must pass with every layout. If a photo cannot be measured, use light text on a strong shade.
- Plain-colour events get the same automatic text colour.
- High contrast: solid panels with borders, system colours, and the photo darkened enough for system text colours.
- Title bar buttons follow the shown event, as on the detail page today.

## Screen sizes

![Editing at all sizes](2026-12-17-ux-revamp/sizes.jpg)

| Space | Browsing | Editing |
| :-- | :-- | :-- |
| Narrow (under 560 wide) | Small previews along the bottom | Event at the top, panel below |
| Short (up to 520 high, 560 or wider) | Previews or dots down the right side | Event on the left, panel on the right |
| Medium (560 to 1000 wide) | Strip | Event at the top, panel at the bottom |
| Wide (over 1000) | Strip | Event on the left, floating panel on the right |
| Very wide (2200 and up) | Strip | As wide, with buttons and panels about a quarter larger (the mockup does not show this yet) |

The first row that fits wins, so a small 640x500 window counts as Short.

Checked at 360x640, 390x844, 844x390, 640x500, 820x1180, 1180x820, 1366x768, 1920x1080 and 3440x1440. No panel may cover the countdown, name or date. Panels scroll when they do not fit. Notches and system bars are respected.

## Keyboard and screen reader

- Everything works without a mouse: arrows browse, Enter switches between previews and dots, Escape goes back, Ctrl+N adds. Focus moves into a panel when it opens and back to its button when it closes.
- A screen reader hears one sentence per event ("Christmas, 7 days, 7 hours left, Friday 25 December") and is not interrupted every second.
- Large system text sizes do not cut anything off.

## Data and updating from the Store version

New nullable columns on `EventCountdowns`, so old databases open as they are:

| Column | Empty means |
| :-- | :-- |
| Layout | Classic |
| Font | Thin |
| Background movement | Drift |
| Celebration effect | Confetti |
| My order position | after the positioned ones, by date |

- Photo strength, photo position and background colour keep their current meaning, and so do the Light and Dark text colours.
- One deliberate change: text colour "Default" follows the app theme today, which can be unreadable on a photo. It becomes Automatic, so some existing events may switch between light and dark text.
- Sort choice and Moving backgrounds are app preferences.
- Unknown values (from a newer version) fall back to the defaults above and are not overwritten unless the user changes them.
- `SqliteMigrationTests` gets a database from the version before this one (with the repeat columns) next to the existing one.

## How it is built

- Today's main page and detail page become one page. The detail page goes away; everything that opened it (notifications, tiles, deep links, the event menu) opens the home page on that event instead.
- The editor stays its own page. Both use one control that draws the event full size, and going between them does not animate the background, so it feels like one place.
- Opening the detail page today also silences that event's notification. That now applies to the event being shown, and must stop applying when another event is shown or the app is in the background. On Windows this silencing can schedule a notification even when notifications are off, which would now happen for every event shown, so it is fixed here (test first).
- Logic without UI (sort order, sleeps, layout gating, readability choice, size breakpoints where practical) goes into `Awaitick.Core` with tests first.
- Standard WinUI controls where they exist: menu flyouts, date and time pickers, toggle and radio patterns. Colours come from theme resources.
- All text in English and Czech.
- Advanced composition effects may go further on Windows than Uno supports today. Other platforms then get a plainer version that still looks finished, and the gap is recorded and filed for Uno.

## Checking it

- Unit tests for sorting, migration, sleeps, gating, automatic text colour, and Czech letters in every bundled font.
- The Windows app in Windows Sandbox at all nine sizes, in light, dark and high contrast, plus an update from the current `main` build with existing events.
- Android, iOS, desktop and WebAssembly: at least compiled. Run where possible, and the PR says plainly what was not run.
- CPU and memory of an open event with movement on and off, compared with `main`, in the PR.
- Before and after screenshots in the PR.

## Left to the builder

Exact spacing, timings and easing, how movement and effects are drawn, which bundled fonts, how photo brightness is measured, control and file structure.

## Calls made for Martin

- The order in date sort puts finished events last.
- Existing events get Drift and Confetti, but keep today's layout and thin digits (Classic, Thin).
- Existing events with "Default" text colour get the automatic one.
- One-off events celebrate for 24 hours, then quietly show how long ago they were.
- A notification or tile opens that event in dots mode.
- All six fonts are free; only layouts are split between free and Pro.
- Czech addresses people formally throughout ("vyspíte"), as the app already does.
- The first launch shows the welcome page instead of jumping into the editor.
- Home fades after 8 seconds in previews mode and 3 seconds in dots mode.
- Dragging while sorted by date or name switches to My order.
- Sleeps counts nights.

## Related

- Covers #441, #444 and #408. PRs #463 and #465 become unnecessary; Martin decides whether to close them.
- #501 (XAML formatting) and #503 (Uno 7) touch the same files, so whichever lands second needs a careful rebase.

## What changed while building

Decisions made on the way, most important first. Where this differs from the text above, this wins.

- **Windows is the main target.** The WinUI build was run and judged; the Skia desktop build got a short check. Uno fallbacks were compiled but mostly not run, and only gaps proven on the desktop build are filed.
- **New events and old events differ on purpose.** New events get Big number, Modern font and photo strength 1.0; existing events keep Classic, Thin and strength 0.8, so an update changes nothing about them.
- **Text colour:** light text unless the photo behind the text is brighter than 0.5 luminance (the plan's "less shade" rule put dark text on a milky veil over bright photos).
- **Blur:** built-in acrylic with a fixed blur instead of a variable Gaussian; no extra dependency, but the amount cannot be tuned.
- **Celebration effects** play once per celebration (event and occurrence), not on every return to the home page, so a trip to Settings does not replay them. They never play with system animations off or in high contrast.
- **Photos and high contrast:** a shown photo is reloaded when the page comes back after a colour or high contrast change; before, it could stay blank.
- **Home modes:** no events and one event show previews or dots as the table says; a second event switches to previews; a tap on the faded stage only wakes it; back from faded dots goes to previews.
- **Fonts:** the modified Playfair file may not keep its Reserved Font Name, so its family is "Awaitick Elegant" (the label stays "Elegant").
- **New event** drops its label at narrow widths on Windows, where the caption buttons leave no room.
- **Language:** Czech is formal throughout, so the Sleeps strings use "vyspíte".
- **Get Pro** back button arrived with the Get Pro redesign, not before; other platforms had none until then.
- **Theme chooser** stays grouped RadioButtons with pictures; swap the control only if arrow keys or position-in-set turn out wrong.
- **First start:** Skip keeps the picks, as in the mockup.
- **Build order:** the app had to build after every task, so old controls and templates were deleted by the task that removed their last user, and the sort menu is one piece used by home and All events.

