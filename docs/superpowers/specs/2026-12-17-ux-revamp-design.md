# Awaitick UX revamp

Date: 2026-12-17. Status: waiting for approval.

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

### Home (the stage)

- One event fills the window: photo, countdown in the event's layout and font, name, date, repeat summary.
- All events wait in a strip along the bottom, each with its photo, days left and name; the one being shown is highlighted. The previews are there on every size, so several countdowns are always visible: about three at once on a phone, and down the right side when the window is short.
- Move between events by selecting in the strip, swiping, or the left and right arrow keys.
- Top right: **New event** (with text), **All events**, **Sort**, **Settings**. On narrow screens Sort is only on the All events page. Users without Pro also get a Get Pro entry in the same place.
- The app opens on the first event in the current order. A notification or tile opens its event on the opened-event page, as today, and Back then shows that event on the stage. Coming back from another page keeps the event that was showing.
- The very first launch still goes straight to the editor, as today. After that, no events means a photo, one friendly line and a **New event** button. While events load, show only the background, never the empty state (#408).
- Right click / long press keeps today's menu: edit, share, duplicate, delete.

### Opened event

![On a phone](2026-12-17-ux-revamp/phone.jpg)

- Selecting the stage (click, tap, Enter) opens the event: the strip and top buttons go away. Only the event is left.
- Swipe left and right, or use the left and right arrow keys, to move through the events in the current order. It stops at the first and last event. In editing, swiping does nothing.
- Dots at the bottom (`PipsPager`) show where you are and can be selected; with many events only some dots show at a time.
- The dots, Back, Edit, Share, Delete and Full screen show for 3 seconds and fade out; any pointer move, tap, swipe or key brings them back. Today's detail page already does this for its toolbar; Back joins in, and the fade works on every platform.
- Full screen works only on Windows today, so its button shows only where it works.
- Back button, Escape and the system back gesture return to the stage, showing the event last swiped to. The system's own edge-swipe back gesture wins over swiping events. In full screen, Escape leaves full screen first.
- Focused or screen-reader-focused buttons never fade.

### All events

- A grid of all events in the current order, each with days, hours and minutes left, ticking live. Tiles grow on large screens so a few events do not look lost (the mockup does not show this yet). Selecting one shows it on the stage.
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
- Effects per event: Confetti (default), Fireworks, Snow, Nothing. While an event celebrates, the effect plays for about 10 seconds when the event is shown, and again from a **Celebrate again** button (a tap already opens the event).
- If the app is open at zero, the change happens live.

### New event, settings, onboarding, Pro page

- **New event:** a gallery of preset photos plus "Your own event", leading into the editor on the photo. The free limit of 3 events stays.
- **Settings, onboarding, Pro page:** same steps and options as today, in the new look. Settings gets **Moving backgrounds**. The Pro page lists the extra layouts.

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

![Stage at all sizes](2026-12-17-ux-revamp/sizes-home.jpg)

![Editing at all sizes](2026-12-17-ux-revamp/sizes.jpg)

| Space | Browsing | Editing |
| :-- | :-- | :-- |
| Narrow (under 560 wide) | Small previews along the bottom | Event at the top, panel below |
| Short (up to 520 high, 560 or wider) | Previews down the right side | Event on the left, panel on the right |
| Medium (560 to 1000 wide) | Strip | Event at the top, panel at the bottom |
| Wide (over 1000) | Strip | Event on the left, floating panel on the right |
| Very wide (2200 and up) | Strip | As wide, with buttons and panels about a quarter larger (the mockup does not show this yet) |

The first row that fits wins, so a small 640x500 window counts as Short.

Checked at 360x640, 390x844, 844x390, 640x500, 820x1180, 1180x820, 1366x768, 1920x1080 and 3440x1440. No panel may cover the countdown, name or date. Panels scroll when they do not fit. Notches and system bars are respected.

## Keyboard and screen reader

- Everything works without a mouse: arrows browse on the stage and in an opened event, Enter opens, Escape goes back, Ctrl+N adds. Focus moves into a panel when it opens and back to its button when it closes.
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

- Home, opened event and editor stay separate pages with their view models, so notifications, tiles and back navigation keep working. They share one control that draws the event full size, and page changes between them do not animate the background, so it feels like one place.
- Logic without UI (sort order, sleeps, layout gating, readability choice, size breakpoints where practical) goes into `Awaitick.Core` with tests first.
- Standard WinUI controls where they exist: menu flyouts, date and time pickers, toggle and radio patterns. Colours come from theme resources.
- All text in English and Czech.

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
- Swiping stops at the ends instead of going round.
- Existing events get Drift and Confetti, but keep today's layout and thin digits (Classic, Thin).
- Existing events with "Default" text colour get the automatic one.
- One-off events celebrate for 24 hours, then quietly show how long ago they were.
- A notification or tile goes to the opened event, not the stage.
- All six fonts are free; only layouts are split between free and Pro.
- Dragging while sorted by date or name switches to My order.
- Sleeps counts nights.

## Related

- Covers #441, #444 and #408. PRs #463 and #465 become unnecessary; Martin decides whether to close them.
- #501 (XAML formatting) and #503 (Uno 7) touch the same files, so whichever lands second needs a careful rebase.
