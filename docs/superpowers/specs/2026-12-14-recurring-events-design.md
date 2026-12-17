# Recurring events - design

Date: 2026-12-14
Status: approved by Martin on 2026-12-15

## Intent

Let a countdown repeat. Today an event has one date; when it passes, the celebration message stays until the user deletes the event. People count down to things that come back: Christmas, a birthday, the end of the work week, Easter. They should set the pattern once and have the countdown restart on its own.

## Goals

- An event can repeat on a pattern about as flexible as a calendar app's.
- Dates that move each year (Easter and similar) are worked out by the app.
- After an occurrence passes, the celebration shows for a time the user chooses, then the countdown restarts for the next occurrence.
- The editor is easy to read at a glance: plain-language choices, a summary sentence, and the next dates.
- Recurrence is a Pro feature.
- Users updating from the current Store version keep every event exactly as it is.

## Non-goals

- Importing calendar files (tracked separately in #509; this design only keeps the door open).
- Exceptions to a pattern ("skip this one"), multiple patterns on one event, or time zones other than the device's.
- Converting existing events to repeating ones automatically.
- A celebration duration for one-off events. They keep today's behaviour: the celebration stays until the event is deleted.

## Anti-goals

- Any update path where an existing event changes date, disappears, or stops notifying.
- An editor that looks like a calendar app's "advanced recurrence" form by default. Custom patterns stay behind "Custom...".

## Constraints

- Data is stored in SQLite (`awaitick.db`, table `EventCountdowns`) through sqlite-net. `CreateTableAsync` adds missing columns on start-up; existing rows read `NULL` for them.
- About 50 places read `EventCountdown.TargetDateTime`: sorting, "has finished", tiles, and the Windows, Android and iOS notification services.
- Pro is a one-time purchase checked through `IStoreService.HasProAsync()`. The editor already gates custom backgrounds on `HasProLicense`.
- Strings exist in `en-US` and `cs-CZ`. Resource keys use underscores, not dots.
- Heads: Windows (WinUI), Desktop, Android, iOS, WebAssembly. Anything in `Awaitick.Core` must build for all of them.

## Approaches

1. **Rule on the event, `TargetDateTime` moves forward (chosen).** The event stores an optional rule. `TargetDateTime` stays "the occurrence being counted down to" and is advanced and saved when the celebration ends. Existing consumers keep reading one date. Old rows have no rule and behave as before.
2. **iCalendar rules through Ical.Net.** Every calendar pattern for free, but a large dependency on five heads, no way to express Easter, and far more expressiveness than a friendly editor can offer.
3. **Store only the series start and compute the next occurrence on every read.** No stored state to go stale, but every consumer of `TargetDateTime` on every head has to learn about rules, and the database can no longer sort by date.

Martin picked approach 1. It limits the new logic to one testable class and makes migration "add nullable columns".

## Decided with Martin

- Recurrence is Pro. The Repeat card shows the gold Pro icon used for custom backgrounds. Choosing anything other than "Doesn't repeat" without Pro opens the Get Pro page and leaves the event non-repeating.
- Approach 1 above.
- Editor layout, as shown in the mockup he reviewed:
  - A **Repeat** card with a ComboBox. Choices are worded from the picked date: "Doesn't repeat", "Every day", "Every week on Friday", "Every weekday (Mon-Fri)", "Every month on day 15", "Every year on 24 December", "A moving date (Easter...)", "Custom...".
  - **Custom...** opens a `ContentDialog`: "Repeat every N days/weeks/months/years"; weekday toggles for weeks; "day 15" or "the third Friday" for months; **Ends**: never, on a date, or after N times.
  - **Moving dates** are an entry in the Repeat list. Choosing it swaps the date picker for a ComboBox of calculated dates; the time picker stays.
  - A summary sentence in the Repeat card description, and the **next four occurrences** shown beneath it.
  - A **Show celebration for** card, visible only when the event repeats: 1 hour, the rest of the day, 1 day (default), 3 days, 1 week, Custom (N hours or days).
  - Main-page tiles of repeating events show a small **repeat badge** with the summary.

## Design

### Data

`EventCountdown` (model) gains:

| Property | Type | Meaning |
| :-- | :-- | :-- |
| `Recurrence` | `RecurrenceRule?` | `null` = one-off |
| `SeriesStart` | `DateTimeOffset?` | First occurrence. Anchor for "every 2 weeks", "day 31" and "after N times" |
| `CelebrationMinutes` | `int?` | `null` = until deleted (one-off). `-1` = the rest of the day |

`EventCountdownEntity` gains three nullable columns: `RecurrenceRule` (text), `SeriesStart`, `CelebrationMinutes`. All nullable so legacy rows read as one-off events.

`RecurrenceRule` fields: `Frequency` (Daily, Weekly, Monthly, Yearly), `Interval` (1-99), `DaysOfWeek` (weekly), `MonthlyMode` (DayOfMonth, NthWeekday), `CalculatedDate` (optional; when set, frequency is yearly), `EndKind` (Never, Until, Count), `Until`, `Count`.

The rule is stored as text in the iCalendar `RRULE` property format, limited to the parts we support, for example `FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10`. A calculated date is our own extension: `FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY`. A string that cannot be parsed is logged and treated as "no recurrence", never as an error. (My call, so #509 can map imported rules directly.)

Every place that copies an event field by field must carry the new fields: `EventCountdownMapper`, `FileDataService.UpdateCountdownInList`, `CountdownsManager.DuplicateAsync`, `EventCountdownSerializerContext`.

### Rule engine

A pure class in `Awaitick.Core` (suggested: `Services/Recurrence/RecurrenceCalculator`), with no UI or storage dependencies. It takes the time zone and "now" as inputs so it can be tested.

- `GetOccurrences(rule, seriesStart, from)`: lazy sequence of occurrences at or after `from`, honouring Ends.
- `ResolveCurrent(rule, seriesStart, celebration, now)`: the occurrence the event should show.
  - The latest occurrence at or before `now`, if `now` is still inside its celebration window.
  - Otherwise the first occurrence after `now`.
  - If the series has ended and nothing is left, the last occurrence. The event then behaves as a finished one-off.
- The celebration window ends at `occurrence + celebration`, or at the next occurrence if that comes first.

Rules it must get right:

- Occurrences are computed in local wall-clock time, then converted, so "Friday 17:00" stays 17:00 across daylight-saving changes.
- Monthly on day 29-31 uses the last day of shorter months. Yearly on 29 February uses 28 February in other years.
- "Nth weekday" comes from the series start: the 5th occurrence of a weekday in its month means "last".
- Weeks start on Monday for "every N weeks".
- Calculated dates (first version): Easter Sunday, Good Friday, Easter Monday, Pentecost, Orthodox Easter, Mother's Day (2nd Sunday of May), Father's Day (3rd Sunday of June), Thanksgiving (US), Black Friday, First Advent Sunday. The existing `EasterEventPreset` algorithm moves here.

### Rolling over

A small service (suggested: `ICountdownRolloverService`) asks the engine for the current occurrence of each repeating event and, when it differs from `TargetDateTime`, saves it through `ICountdownsDataService.UpdateCountdownAsync` and sends `CountdownUpdatedMessage`. Saving through that path already refreshes tiles and notifications, and the message already refreshes the main-page tile.

It runs:

- at start-up, before notifications are rescheduled in `App.xaml.cs`;
- when the main page is navigated to and when the app resumes;
- live, when a visible countdown's celebration window ends (`CountdownViewModel.UpdateBindings` detects it; the view model asks the manager to roll over).

`CountdownViewModel.HasFinished` keeps its meaning (the occurrence has passed), so the celebration shows during the window and the countdown returns after the rollover. The main list re-sorts when an event's date changes.

### Notifications

The platform services schedule one notification per event, at `TargetDateTime`, keyed by event id. If the user does not open the app between occurrences, the following occurrence would go unannounced. So for repeating events:

- Schedule the next 3 occurrences ahead (constant; builder may tune, iOS allows 64 pending in total), each with its own id derived from the event id and occurrence.
- Top up on every start-up, rollover and edit. Unscheduling an event removes all of its pending notifications.
- Fix the Android `BootReceiver`, which still reads the old `events.data` file: it must read events from SQLite and use the same look-ahead.

### Editor and view models

`CountdownEditorViewModel` gains the repeat choice, the custom rule fields, the calculated date, the celebration choice, a `RecurrenceSummary` string and an `UpcomingOccurrences` list. Saving sets `SeriesStart` to the picked date and time, and `TargetDateTime` to the resolved current occurrence. Editing the date, time or rule of an existing repeating event restarts the series from the edited values.

The summary sentence comes from one formatter in Core, used by the editor, the tile badge and the detail page. It must be localised properly for Czech, including plural forms (1 / 2-4 / 5+).

XAML follows the `winui-design` rules: `SettingsCard`/`SettingsExpander` like the rest of the editor, `ComboBox` for 4+ choices, `NumberBox` for N, `ContentDialog` for Custom, theme brushes only, `AutomationProperties.Name` on the weekday toggles, 4px spacing grid.

### Presets

`EventPreset` gains an optional rule: yearly for fixed-date presets, the Easter calculated date for Easter. When the user has Pro, an event created from a preset repeats by default; without Pro it is a one-off as today. (My call.)

### Migration

- New columns are nullable and added by `CreateTableAsync`. A legacy row has no rule, no series start and no celebration duration, so it reads as a one-off whose celebration stays until deleted: today's behaviour.
- No data is rewritten on update. Nothing is converted.
- A test builds a database with the current schema and rows, opens it with the new service, and asserts every field is unchanged and the new ones are empty.
- If an older build ever opened the newer database, it would see valid one-off events.

### Testing

Test-first for the engine and the rule text format: every frequency, intervals, month-end and leap-day clamping, daylight-saving transitions, Ends, each calculated date against known years, `ResolveCurrent` around the celebration window, and the app-not-opened-for-months case. Plus the migration test above, mapper round-trips and editor view-model tests for Pro gating and the summary.

`main` has no test project. This branch adds a minimal `tests/Awaitick.Core.Tests`; it gets reconciled with the one in PR #497 later (Martin's decision).

## Calls made after the builder check (mine, not Martin's)

- **Editing a repeating event:** the date picker shows the occurrence currently being counted down to. The series restarts (new `SeriesStart`) only when the date, time or rule actually changed. Renaming or restyling leaves the series, and its "after N times" count, alone.
- **Converting and past dates:** a one-off can be turned into a repeating event in the editor. A start date in the past is allowed ("birthday, first on 3 March 1990"); the current occurrence is resolved at save time, and "after N times" counts occurrences that have already passed.
- **Pro and rollover:** only the editor is gated. Rollover and notifications never check the licence, so the rollover service has no store dependency and events with a rule keep working offline or if Pro cannot be confirmed.
- **Time zone:** the wall-clock time comes from `SeriesStart` as saved (its local date and time, ignoring the stored offset) and is interpreted in the device's current time zone. "Friday 17:00" stays 17:00 wherever the user is.
- **Suppress and snooze:** apply to the current occurrence's notification only.
- **A finished series** (Until or Count reached) keeps its last occurrence and its celebration stays until the event is deleted, exactly like a one-off. No new "ended" state.
- **"The rest of the day"** means until local midnight following the occurrence. An occurrence at 23:30 celebrates for 30 minutes.

## Left to the builder

- Names and file layout of the new classes.
- Whether the Custom dialog goes through `IDialogService` or is hosted by the view.
- Exact glyphs, and the visual treatment of the tile badge and occurrence chips.
- The notification look-ahead count and id scheme per platform.
- Splitting the work into commits and, if it helps review, into a small stack (engine and data first, then UI, then notifications).

## Answered by Martin (2026-12-15)

- **Tests:** add a minimal test project on this branch; reconcile with #497 later.
- **Moving dates:** the first-version list stays as written.

## What changed while building (2026-12-15)

- **Series start is a wall-clock value in storage.** SQLite returns `DateTimeOffset` in UTC, so the `SeriesStart` column is a `DateTime` (date and time only). The model keeps a `DateTimeOffset` built with the device's current offset.
- **"Third Friday" lives on the rule** (`WeekdayOrdinal`, stored as `BYDAY=3FR`) instead of being derived from the series start.
- **Changing only the time keeps the series' first day** (so "day 31" stays 31 and "after N times" keeps counting); changing the date or the pattern restarts the series.
- **Celebration lengths as long as the shortest gap between occurrences are not offered**; the length an event was saved with is never changed by opening it.
- **Summary dates follow the culture** ("December 24" in en-US).
- **The Pro gate shows the existing Awaitick Pro dialog** rather than navigating to the Get Pro page. Without Pro, an existing repeating event can be switched off and back to what it was, nothing else.
- **Android boot** reschedules only when the notifications switch is on, through a small copy of the switch the receiver can read without starting the app.
- **Found and fixed on the way:** edit shifted an event's time by the UTC offset; preset dates across a daylight-saving change were an hour off; the Pro dialog showed a missing-string placeholder.
