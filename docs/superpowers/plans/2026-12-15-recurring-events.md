# Recurring Events Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A countdown can repeat on a calendar-style pattern (including calculated dates such as Easter), celebrates for a user-chosen time, then restarts for the next occurrence.

**Architecture:** An optional rule is stored on the event. `TargetDateTime` stays "the occurrence being counted down to" and a rollover service moves it forward when the celebration ends. All date maths lives in one pure class (`RecurrenceCalculator`); the editor's repeat logic lives in two small view models that have no UI dependencies, so both are unit tested.

**Tech Stack:** Uno Platform (Uno.Sdk 6.6.0-dev.216), .NET 10, CommunityToolkit.Mvvm, sqlite-net-e, MSTest.Sdk 4.2.3 on Microsoft.Testing.Platform.

**Spec:** `docs/superpowers/specs/2026-12-14-recurring-events-design.md`

## Global Constraints

- Existing events must not change date, disappear or stop notifying after the update. New database columns are nullable; no data is rewritten.
- Recurrence is Pro. Only the editor is gated; rollover and notifications never check the licence.
- Strings go in both `src/Awaitick/Strings/en-US/Resources.resw` and `cs-CZ/Resources.resw`. Keys use underscores, never dots (except the `x:Uid` property suffix the resw format needs).
- `Awaitick.Core` must build for every head: android, ios, maccatalyst, windows10.0.26100, desktop, browserwasm, and now plain `net10.0` for tests.
- C# style: file-scoped namespaces, nullable enabled, `Type x = new();`, always braces, expression bodies for one-liners, tabs, CRLF. Comments only where the code is not self-explanatory.
- XAML follows `/winui-design`: `SettingsCard`/`SettingsExpander`, `ComboBox` for 4+ choices, `NumberBox`, `ContentDialog`, `{ThemeResource}` brushes, `x:Bind` with explicit `Mode`, `AutomationProperties.Name` on icon-only and toggle controls, 4px grid.
- Build with `"C:\Program Files\Microsoft Visual Studio\18\Insiders\MSBuild\Current\Bin\amd64\MSBuild.exe" src/Awaitick/Awaitick.csproj /r /p:TargetFramework=<tfm> /v:q` (`dotnet build` of the app fails with UNOB0008). Tests: `dotnet test tests/Awaitick.Core.Tests/Awaitick.Core.Tests.csproj`. Set `MSBUILDDISABLENODEREUSE=1` if a build hangs.
- Do not pin `global.json` to an SDK version (the dev machine has SDK 11 only, with the .NET 10 runtime).
- Commits: a bug fix and its test are two commits, fix first. Every commit message ends with the `Co-Authored-By` and `Claude-Session` lines.

## Review Focus

1. **Stored rule text is damaged or hostile** (`INTERVAL=0`, `COUNT=0`, `FREQ=HOURLY`, empty `BYDAY`, garbage): the event loads as a one-off, nothing throws, nothing loops forever. Test in Task 1.
2. **The series is already over when it is saved** (past start + "after 3 times", or "until" in the past): saving works, the event shows as finished with its last occurrence, the upcoming list is empty. Tests in Tasks 3 and 7.
3. **Celebration is as long as, or longer than, the gap between occurrences** (daily event, 1-week celebration): the window is cut at the next occurrence and the editor does not offer such durations. Tests in Tasks 3 and 7.
4. **A Pro user loses Pro (or the store is unreachable) and opens a repeating event in the editor**: the existing rule is shown and saved untouched; only choosing a *different* repeating option asks for Pro. Test in Task 7.
5. **The clock does something odd**: an occurrence that falls in a daylight-saving gap (02:30 on the spring-forward night) and a device whose time zone changed since the event was saved. The time shifts forward by the gap; the wall-clock time is kept in the new zone. Tests in Task 2.

---

## File map

| File | Responsibility |
| :-- | :-- |
| `tests/Awaitick.Core.Tests/` (new project) | All unit tests. Same shape as PR #497 so the two reconcile cleanly. |
| `src/Awaitick.Core/Models/Recurrence/RecurrenceRule.cs` (+ enums in the same folder) | The rule, as data. |
| `src/Awaitick.Core/Services/Recurrence/RecurrenceRuleSerializer.cs` | Rule ⇄ `RRULE`-style text. |
| `src/Awaitick.Core/Services/Recurrence/CalculatedDates.cs` | Easter and friends for a given year. |
| `src/Awaitick.Core/Services/Recurrence/RecurrenceCalculator.cs` | Occurrences, current occurrence, celebration end. |
| `src/Awaitick.Core/Services/Recurrence/RecurrenceSummaryFormatter.cs` | The plain-language sentence. |
| `src/Awaitick.Core/Services/Recurrence/CountdownRolloverService.cs` (+ interface) | Moves `TargetDateTime` forward and tells the app. |
| `src/Awaitick.Core/Services/ScheduledNotification/NotificationOccurrencePlanner.cs` | Which times to schedule for an event. |
| `src/Awaitick.Core/ViewModels/RecurrenceEditorViewModel.cs`, `CustomRecurrenceViewModel.cs` | Editor state for Repeat and Celebration cards and the Custom dialog. |
| `src/Awaitick.Core/Dialogs/CustomRecurrenceDialog.xaml(.cs)` | The Custom dialog. |
| Modified: `EventCountdown`, `EventCountdownEntity`, `EventCountdownMapper`, `SqliteDataService`, `FileDataService`, `CountdownsManager`, `ICountdownsManager`, `CountdownViewModel`, `CountdownEditorViewModel`, `MainViewModel`, `EventPreset` + subclasses, `NotificationConstants`, the three platform `ScheduledNotificationService`s, `BootReceiver`, `App.xaml.cs`, `CountdownEditorView.xaml`, `EventCountdownDisplayControl.xaml`, both `Resources.resw`, `Awaitick.slnx`, `global.json`, `ci.yml`, `Awaitick.Core.csproj` |

---

### Task 1: Test project, rule model and rule text format

**Files:**
- Create: `tests/Awaitick.Core.Tests/Awaitick.Core.Tests.csproj`, `tests/Awaitick.Core.Tests/MSTestSettings.cs`, `tests/Awaitick.Core.Tests/Recurrence/RecurrenceRuleSerializerTests.cs`
- Create: `src/Awaitick.Core/Models/Recurrence/RecurrenceRule.cs`, `RecurrenceFrequency.cs`, `MonthlyRecurrenceMode.cs`, `RecurrenceEndKind.cs`, `CalculatedDate.cs`
- Create: `src/Awaitick.Core/Services/Recurrence/RecurrenceRuleSerializer.cs`
- Modify: `src/Awaitick.Core/Awaitick.Core.csproj` (add `net10.0;` as the first target framework; add `<InternalsVisibleTo Include="Awaitick.Core.Tests" />`), `global.json`, `Awaitick.slnx`, `.github/workflows/ci.yml`

**Interfaces:**
- Produces:

```csharp
namespace Awaitick.Core.Models.Recurrence;
public enum RecurrenceFrequency { Daily, Weekly, Monthly, Yearly }
public enum MonthlyRecurrenceMode { DayOfMonth, NthWeekday }
public enum RecurrenceEndKind { Never, Until, Count }
public enum CalculatedDate { EasterSunday, GoodFriday, EasterMonday, Pentecost, OrthodoxEaster, MothersDay, FathersDay, Thanksgiving, BlackFriday, FirstAdventSunday }

public sealed record RecurrenceRule
{
	public RecurrenceFrequency Frequency { get; init; }
	public int Interval { get; init; } = 1;                       // 1-99
	public IReadOnlyList<DayOfWeek> DaysOfWeek { get; init; } = []; // weekly: days; monthly NthWeekday: exactly one
	public MonthlyRecurrenceMode MonthlyMode { get; init; }
	public int WeekdayOrdinal { get; init; }                      // NthWeekday only: 1-4, or -1 for last
	public CalculatedDate? CalculatedDate { get; init; }          // set => Frequency is Yearly
	public RecurrenceEndKind EndKind { get; init; }
	public DateOnly? Until { get; init; }                         // inclusive, local date
	public int? Count { get; init; }
}

namespace Awaitick.Core.Services.Recurrence;
public static class RecurrenceRuleSerializer
{
	public static string Serialize(RecurrenceRule rule);
	public static bool TryParse(string? text, [NotNullWhen(true)] out RecurrenceRule? rule);
}
```

The spec derives "third Friday" from the series start; storing `WeekdayOrdinal` on the rule instead is my call: same behaviour, the rule is self-contained and maps 1:1 to `BYDAY=3FR` for #509. Rules compare by serialized text (the record's list member breaks value equality).

- [ ] **Step 1: Scaffold the test project**, copying PR #497 exactly: csproj `Sdk="MSTest.Sdk"`, `TargetFramework` `net10.0`, `LangVersion` `latest`, implicit usings, nullable, project reference to Core; `MSTestSettings.cs` with `[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]`; `global.json` gains `"MSTest.Sdk": "4.2.3"` under `msbuild-sdks` and `"test": { "runner": "Microsoft.Testing.Platform" }`; slnx gains the project; `ci.yml` gains a step after the build: `dotnet test tests/Awaitick.Core.Tests/Awaitick.Core.Tests.csproj` (pwsh).

- [ ] **Step 2: Write the failing tests** (`RecurrenceRuleSerializerTests`):

```csharp
[TestMethod]
[DataRow("FREQ=DAILY")]
[DataRow("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10")]
[DataRow("FREQ=MONTHLY;BYDAY=3FR")]
[DataRow("FREQ=MONTHLY;BYDAY=-1FR;UNTIL=20271231")]
[DataRow("FREQ=YEARLY")]
[DataRow("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY")]
public void RoundTrips(string text)
{
	Assert.IsTrue(RecurrenceRuleSerializer.TryParse(text, out var rule));
	Assert.AreEqual(text, RecurrenceRuleSerializer.Serialize(rule));
}

[TestMethod]
public void ParsesFields()
{
	Assert.IsTrue(RecurrenceRuleSerializer.TryParse("FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH;COUNT=10", out var rule));
	Assert.AreEqual(RecurrenceFrequency.Weekly, rule.Frequency);
	Assert.AreEqual(2, rule.Interval);
	CollectionAssert.AreEqual(new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday }, rule.DaysOfWeek.ToArray());
	Assert.AreEqual(RecurrenceEndKind.Count, rule.EndKind);
	Assert.AreEqual(10, rule.Count);
}

[TestMethod]
[DataRow(null)] [DataRow("")] [DataRow("garbage")] [DataRow("FREQ=HOURLY")]
[DataRow("FREQ=DAILY;INTERVAL=0")] [DataRow("FREQ=DAILY;INTERVAL=100")] [DataRow("FREQ=DAILY;INTERVAL=x")]
[DataRow("FREQ=DAILY;COUNT=0")] [DataRow("FREQ=WEEKLY;BYDAY=")] [DataRow("FREQ=WEEKLY;BYDAY=XX")]
[DataRow("FREQ=MONTHLY;BYDAY=5FR")] [DataRow("FREQ=DAILY;UNTIL=notadate")]
[DataRow("FREQ=YEARLY;X-AWAITICK-DATE=PANCAKE_DAY")] [DataRow("FREQ=DAILY;COUNT=3;UNTIL=20270101")]
public void RejectsInvalid(string? text)
{
	Assert.IsFalse(RecurrenceRuleSerializer.TryParse(text, out var rule));
	Assert.IsNull(rule);
}

[TestMethod]
public void IsCaseInsensitiveAndIgnoresUnknownParts() =>
	Assert.IsTrue(RecurrenceRuleSerializer.TryParse("freq=daily;WKST=MO", out _));
```

- [ ] **Step 3: Run** `dotnet test tests/Awaitick.Core.Tests/Awaitick.Core.Tests.csproj`. Expected: build fails (types missing). If instead Core fails to build for `net10.0` for reasons unrelated to the new types, fix that first; PR #497 (`origin/test/template-03-core-tests`) shows the working setup.

- [ ] **Step 4: Implement the types and the serializer.** Format rules: parts joined by `;` in the order `FREQ`, `INTERVAL` (omitted when 1), `BYDAY`, `X-AWAITICK-DATE`, `COUNT`, `UNTIL`. Day codes `MO TU WE TH FR SA SU`, written Monday-first. `UNTIL` is `yyyyMMdd`. Calculated date names are the enum names in `UPPER_SNAKE` (`EASTER_SUNDAY`, `GOOD_FRIDAY`, `EASTER_MONDAY`, `PENTECOST`, `ORTHODOX_EASTER`, `MOTHERS_DAY`, `FATHERS_DAY`, `THANKSGIVING`, `BLACK_FRIDAY`, `FIRST_ADVENT_SUNDAY`). `TryParse` never throws.

- [ ] **Step 5: Run tests.** Expected: all pass.

- [ ] **Step 6: Build** the desktop head (`/p:TargetFramework=net10.0-desktop`). Expected: 0 errors.

- [ ] **Step 7: Commit** `test: Add Core test project` (scaffold files) and `feat: Add recurrence rule and its text format`.

### Task 2: Calculated dates and occurrences

**Files:**
- Create: `src/Awaitick.Core/Services/Recurrence/CalculatedDates.cs`, `RecurrenceCalculator.cs`
- Test: `tests/Awaitick.Core.Tests/Recurrence/CalculatedDatesTests.cs`, `RecurrenceCalculatorOccurrencesTests.cs`

**Interfaces:**
- Consumes: Task 1 types.
- Produces:

```csharp
public static class CalculatedDates
{
	public static DateOnly Get(CalculatedDate date, int year);
}

public sealed class RecurrenceCalculator
{
	public RecurrenceCalculator(TimeZoneInfo timeZone);
	// Lazy, ascending, occurrences >= from. Honours Until/Count. Count is counted from the series start.
	public IEnumerable<DateTimeOffset> GetOccurrences(RecurrenceRule rule, DateTimeOffset seriesStart, DateTimeOffset from);
}
```

- [ ] **Step 1: Write the failing calculated-date tests.** One `DataRow` test asserting `CalculatedDates.Get(date, year) == new DateOnly(y, m, d)`:

| Date | 2027 | 2028 | 2029 |
| :-- | :-- | :-- | :-- |
| EasterSunday | 03-28 | 04-16 | 04-01 |
| GoodFriday | 03-26 | 04-14 | 03-30 |
| EasterMonday | 03-29 | 04-17 | 04-02 |
| Pentecost | 05-16 | 06-04 | 05-20 |
| OrthodoxEaster | 05-02 | 04-16 | 04-08 |
| MothersDay | 05-09 | 05-14 | 05-13 |
| FathersDay | 06-20 | 06-18 | 06-17 |
| Thanksgiving | 11-25 | 11-23 | 11-22 |
| BlackFriday | 11-26 | 11-24 | 11-23 |
| FirstAdventSunday | 11-28 | 12-03 | 12-02 |

- [ ] **Step 2: Run, see it fail, implement `CalculatedDates`.** Western Easter: move the algorithm out of `EasterEventPreset` (Task 9 makes the preset call this). Pentecost = Easter + 49 days. Orthodox Easter: Meeus Julian algorithm + 13 days (valid 1900-2099). Mother's Day 2nd Sunday of May, Father's Day 3rd Sunday of June, Thanksgiving 4th Thursday of November, Black Friday the day after, First Advent the 4th Sunday before 25 December. Run: pass. Commit `feat: Calculate moving dates`.

- [ ] **Step 3: Write the failing occurrence tests.** All use `TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague")` unless stated; a helper `P(y, M, d, h, m)` builds a `DateTimeOffset` with Prague's offset for that instant. Each asserts `GetOccurrences(...).Take(n)` equals the list.

| Test | Rule text | Series start | From | Expected |
| :-- | :-- | :-- | :-- | :-- |
| Daily | `FREQ=DAILY` | 2027-01-01 09:00 | start | 01-01, 01-02, 01-03 09:00 |
| EveryThirdDay | `FREQ=DAILY;INTERVAL=3` | 2027-01-01 09:00 | 2027-01-02 00:00 | 01-04, 01-07 |
| WeeklyDefaultsToStartWeekday | `FREQ=WEEKLY` | Fri 2027-03-19 17:00 | start | 03-19, 03-26, 04-02 |
| BiweeklyTueThu | `FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH` | Tue 2027-01-05 08:00 | start | 01-05, 01-07, 01-19, 01-21 |
| WeeklyStartNotOnListedDay | `FREQ=WEEKLY;BYDAY=FR` | Wed 2027-01-06 08:00 | start | 01-08, 01-15 |
| MonthlyDay31Clamps | `FREQ=MONTHLY` | 2027-01-31 12:00 | start | 01-31, 02-28, 03-31, 04-30 |
| MonthlyThirdFriday | `FREQ=MONTHLY;BYDAY=3FR` | 2027-01-15 12:00 | start | 01-15, 02-19, 03-19 |
| MonthlyLastFriday | `FREQ=MONTHLY;BYDAY=-1FR` | 2027-01-29 12:00 | start | 01-29, 02-26, 03-26 |
| YearlyLeapDayClamps | `FREQ=YEARLY` | 2028-02-29 10:00 | start | 2028-02-29, 2029-02-28, 2030-02-28, 2031-02-28, 2032-02-29 |
| YearlyEaster | `FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY` | 2026-12-15 08:00 | start | 2027-03-28, 2028-04-16, 2029-04-01, all 08:00 |
| CountLimits | `FREQ=DAILY;COUNT=3` | 2027-01-01 09:00 | start | exactly 01-01, 01-02, 01-03 |
| CountCountsFromStart | `FREQ=DAILY;COUNT=3` | 2027-01-01 09:00 | 2027-01-03 00:00 | exactly 01-03 |
| CountExhausted | `FREQ=DAILY;COUNT=3` | 2027-01-01 09:00 | 2027-02-01 00:00 | empty |
| UntilIsInclusive | `FREQ=DAILY;UNTIL=20270102` | 2027-01-01 09:00 | start | exactly 01-01, 01-02 |
| KeepsWallClockAcrossDst | `FREQ=WEEKLY` | Fri 2027-03-19 17:00 | start | 03-19 17:00 +01:00, 03-26 17:00 +01:00, 04-02 17:00 +02:00 |
| DstGapShiftsForward | `FREQ=DAILY` | 2027-03-27 02:30 | start | 03-27 02:30 +01:00, 03-28 03:30 +02:00, 03-29 02:30 +02:00 |
| UsesWallClockInCurrentZone | `FREQ=DAILY` | `new DateTimeOffset(2027,1,1,17,0,0, TimeSpan.FromHours(1))`, calculator built with `America/New_York` | start | first is 2027-01-01 17:00 -05:00 |
| OldStartIsFast | `FREQ=DAILY` | 1990-01-01 09:00 | 2027-01-01 00:00 | first is 2027-01-01 09:00 (test has `[Timeout(2000)]`) |

- [ ] **Step 4: Run, see them fail, implement `GetOccurrences`.** Work in local wall-clock time: take `seriesStart.DateTime` (ignoring its offset) as the local start; generate local date-times; convert each with the calculator's zone (invalid local time: add the gap; ambiguous: the earlier instant). Weeks start on Monday. Weekly with no `BYDAY` uses the start's weekday. Monthly `DayOfMonth` and yearly use the start's day (and month), clamped to the month's last day. A calculated date uses the start's time of day and the years from the start's year on. The series' first occurrence is the first pattern match at or after the start. Run: pass.

- [ ] **Step 5: Commit** `feat: Compute recurrence occurrences`.

### Task 3: Current occurrence and celebration window

**Files:**
- Modify: `src/Awaitick.Core/Services/Recurrence/RecurrenceCalculator.cs`
- Test: `tests/Awaitick.Core.Tests/Recurrence/RecurrenceCalculatorResolveTests.cs`

**Interfaces:**
- Produces:

```csharp
public const int RestOfDay = -1;            // on RecurrenceCalculator; value of CelebrationMinutes
public const int DefaultCelebrationMinutes = 1440;

// The occurrence the event should show at `now`.
public DateTimeOffset ResolveCurrent(RecurrenceRule rule, DateTimeOffset seriesStart, int? celebrationMinutes, DateTimeOffset now);

// When the celebration of `occurrence` ends and the next countdown starts; null when there is no next occurrence.
public DateTimeOffset? GetCelebrationEnd(RecurrenceRule rule, DateTimeOffset seriesStart, int? celebrationMinutes, DateTimeOffset occurrence);
```

- [ ] **Step 1: Write the failing tests** (Prague; yearly rule `FREQ=YEARLY`, start 2026-12-24 18:00, celebration 1440 unless stated):

| Test | Setup | Now | Expected `ResolveCurrent` |
| :-- | :-- | :-- | :-- |
| BeforeFirst | | 2026-12-15 12:00 | 2026-12-24 18:00 |
| DuringCelebration | | 2026-12-25 17:59 | 2026-12-24 18:00 |
| AfterCelebration | | 2026-12-25 18:00 | 2027-12-24 18:00 |
| NotOpenedForYears | | 2029-06-01 12:00 | 2029-12-24 18:00 |
| RestOfDayEndsAtMidnight | celebration `RestOfDay` | 2026-12-24 23:59 → 2026-12-24; 2026-12-25 00:00 → 2027-12-24 | |
| RestOfDayLateEvent | start 2026-12-24 23:30, `RestOfDay` | `GetCelebrationEnd` of the first occurrence = 2026-12-25 00:00 | |
| CelebrationCutAtNextOccurrence | `FREQ=DAILY`, start 2027-01-01 09:00, celebration 10080 | `GetCelebrationEnd(…, 01-02 09:00)` = 01-03 09:00; now 01-03 09:00 → 01-03 09:00 | |
| NullCelebrationRunsToNextOccurrence | celebration `null` | 2027-06-01 → 2026-12-24; `GetCelebrationEnd` = 2027-12-24 18:00 | |
| FinishedSeriesKeepsLast | `FREQ=DAILY;COUNT=3`, start 2027-01-01 09:00 | 2027-02-01 | 2027-01-03 09:00, and `GetCelebrationEnd` of it is `null` |
| PastStartResolvesToNow | `FREQ=YEARLY`, start 1990-03-03 00:00 | 2026-12-15 | 2027-03-03 00:00 |

- [ ] **Step 2: Run, see them fail, implement.** `GetCelebrationEnd` = the earlier of (occurrence + minutes, or local midnight after the occurrence for `RestOfDay`, or no limit for `null`) and the next occurrence; `null` if there is no next occurrence. `ResolveCurrent`: latest occurrence ≤ now if now < its celebration end (or it has none); else the first occurrence > now; if none, the last occurrence. Run: pass.

- [ ] **Step 3: Commit** `feat: Resolve the current occurrence and celebration window`.

### Task 4: Storage and migration

**Files:**
- Modify: `src/Awaitick.Core/Models/EventCountdown.cs`, `Models/Database/EventCountdownEntity.cs`, `Services/Data/EventCountdownMapper.cs`, `Services/Data/SqliteDataService.cs`, `Services/Data/FileDataService.cs` (`UpdateCountdownInList`), `Services/Countdowns/CountdownsManager.cs` (`DuplicateAsync`)
- Test: `tests/Awaitick.Core.Tests/Data/EventCountdownMapperTests.cs`, `SqliteMigrationTests.cs`

**Interfaces:**
- Produces:

```csharp
// EventCountdown
public RecurrenceRule? Recurrence { get; set; }
public DateTimeOffset? SeriesStart { get; set; }
public int? CelebrationMinutes { get; set; }
[JsonIgnore] public bool IsRecurring => Recurrence is not null && SeriesStart is not null;

// EventCountdownEntity: public string? RecurrenceRule; public DateTimeOffset? SeriesStart; public int? CelebrationMinutes;

// SqliteDataService
public const string DatabaseFileName = "awaitick.db";
public Task InitializeAsync(string databasePath);   // InitializeAsync() calls this with the LocalFolder path
```

`EventCountdown.Recurrence` must survive the legacy JSON context too: mark it `[JsonIgnore]` and add a `string? RecurrenceRuleText` JSON property that goes through the serializer, or register a converter. Either is fine; `events.data` is legacy and unregistered.

- [ ] **Step 1: Write the failing tests.**

```csharp
[TestMethod]
public void MapperRoundTripsRecurrence()   // entity.RecurrenceRule == "FREQ=WEEKLY;BYDAY=FR"; model back has equal serialized rule, SeriesStart, CelebrationMinutes

[TestMethod]
public void MapperTreatsBrokenRuleAsOneOff() // entity.RecurrenceRule = "garbage" -> model.Recurrence is null, no throw, other fields intact

[TestMethod]
public async Task LegacyDatabaseOpensUnchanged()
```

`LegacyDatabaseOpensUnchanged`: in a temp file, use a raw `SQLiteConnection` to run the shipped schema verbatim —
`CREATE TABLE "EventCountdowns" ("Id" varchar primary key not null, "Name" varchar, "CelebrationMessage" varchar, "TargetDateTime" bigint, "BackgroundImageUri" varchar, "TextTheme" integer, "BackgroundImageOpacity" float, "BackgroundColor" varchar)` — (confirm against what sqlite-net generates for the entity at commit `f2bf0d8`; note it predates `BackgroundImageVerticalPosition`) and insert two rows. Then `new SqliteDataService(NullLogger<SqliteDataService>.Instance).InitializeAsync(path)`, `GetCountdownsAsync()`, and assert for both rows: every original field equal, `Recurrence` null, `SeriesStart` null, `CelebrationMinutes` null, `IsRecurring` false. Then update one row to a repeating event, reopen with a fresh service and assert it round-trips while the other row is still untouched.

- [ ] **Step 2: Run, see them fail, implement.** The mapper logs a warning (via `typeof(EventCountdownMapper).Log()`) when a non-empty rule fails to parse. Copy the three fields in `FileDataService.UpdateCountdownInList` and `CountdownsManager.DuplicateAsync`. Run: pass.

- [ ] **Step 3: Build** `net10.0-desktop` and `net10.0-windows10.0.26100`. Expected: 0 errors.

- [ ] **Step 4: Commit** `feat: Store recurrence on events`.

### Task 5: Summary sentence

**Files:**
- Create: `src/Awaitick.Core/Services/Recurrence/RecurrenceSummaryFormatter.cs`
- Modify: both `Resources.resw`
- Test: `tests/Awaitick.Core.Tests/Recurrence/RecurrenceSummaryFormatterTests.cs`, `tests/Awaitick.Core.Tests/Helpers/ReswStringLocalizer.cs`

**Interfaces:**
- Produces:

```csharp
public sealed class RecurrenceSummaryFormatter
{
	public RecurrenceSummaryFormatter(IStringLocalizer localizer, CultureInfo? culture = null); // null => CurrentUICulture
	public static RecurrenceSummaryFormatter Current { get; }   // lazy, from Ioc.Default, like Localizer.Instance
	public string Format(RecurrenceRule rule, DateTimeOffset seriesStart);
	public string GetCalculatedDateName(CalculatedDate date);
	public string GetOrdinalWeekday(int ordinal, DayOfWeek day);  // "third Friday", "last Friday"
}
```

- [ ] **Step 1: Test helper.** `ReswStringLocalizer : IStringLocalizer` loads `src/Awaitick/Strings/<culture>/Resources.resw` (linked into the test output via `<Content Include="..\..\src\Awaitick\Strings\**\*.resw" LinkBase="Strings" CopyToOutputDirectory="PreserveNewest" />`) and serves `data/@name → value`; missing key returns a `LocalizedString` with `resourceNotFound: true`. This makes the tests check the real strings.

- [ ] **Step 2: Write the failing tests.** Start dates as in Task 2's table.

| Rule | en-US | cs-CZ |
| :-- | :-- | :-- |
| `FREQ=DAILY` | Every day | Každý den |
| `FREQ=DAILY;INTERVAL=2` | Every 2 days | Každé 2 dny |
| `FREQ=DAILY;INTERVAL=5` | Every 5 days | Každých 5 dní |
| `FREQ=WEEKLY` (Fri start) | Every week on Friday | Každý týden v pátek |
| `FREQ=WEEKLY;INTERVAL=2;BYDAY=TU,TH` | Every 2 weeks on Tuesday and Thursday | Každé 2 týdny v úterý a čtvrtek |
| `FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR` | Every weekday (Mon-Fri) | Každý pracovní den (Po-Pá) |
| `FREQ=MONTHLY` (15th) | Every month on day 15 | Každý měsíc 15. den |
| `FREQ=MONTHLY;BYDAY=3FR` | Every month on the third Friday | Každý měsíc třetí pátek |
| `FREQ=MONTHLY;BYDAY=-1FR` | Every month on the last Friday | Každý měsíc poslední pátek |
| `FREQ=YEARLY` (24 Dec) | Every year on 24 December | Každý rok 24. prosince |
| `FREQ=YEARLY;INTERVAL=5` (24 Dec) | Every 5 years on 24 December | Každých 5 let 24. prosince |
| `FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY` | Every year on Easter Sunday | Každý rok na Velikonoční neděli |
| `FREQ=DAILY;COUNT=10` | Every day, 10 times | Každý den, 10krát |
| `FREQ=DAILY;UNTIL=20271231` | Every day, until 31 December 2027 | Každý den, do 31. prosince 2027 |

Plus one test that every `CalculatedDate` value has a non-missing name in both languages, and one that both resw files contain the same set of `Recurrence_*` and `Celebration_*` keys.

- [ ] **Step 3: Run, see them fail, implement and add strings.** Key scheme: `Recurrence_Every_<Unit>_<One|Few|Many>` (format arg: interval), `Recurrence_On_Weekdays`, `Recurrence_Weekdays`, `Recurrence_Monthly_Day`, `Recurrence_Monthly_Nth`, `Recurrence_Ordinal_<1|2|3|4|Last>`, `Recurrence_Yearly_On`, `Recurrence_End_Count_<One|Few|Many>`, `Recurrence_End_Until`, `Recurrence_List_And`, `CalculatedDate_<EnumName>`. Plural form: Czech 1 → `One`, 2-4 → `Few`, else `Many`; every other language 1 → `One`, else `Many` (en-US still defines `Few`, equal to `Many`, so the key sets match). Day and month names come from the culture's `DateTimeFormat`; Czech needs the accusative weekday ("v pátek", "ve středu", "v sobotu") and genitive month, so use `Recurrence_Weekday_On_<DayOfWeek>` keys for weekdays and `MonthGenitiveNames` for months. Calculated date names in Czech sentences use `CalculatedDate_On_<EnumName>` ("na Velikonoční neděli", "na Den matek"). Run: pass.

- [ ] **Step 4: Commit** `feat: Describe a recurrence in plain language`.

### Task 6: Rolling over

**Files:**
- Create: `src/Awaitick.Core/Services/Recurrence/ICountdownRolloverService.cs`, `CountdownRolloverService.cs`
- Modify: `src/Awaitick/App.xaml.cs` (register `RecurrenceCalculator` as a singleton built with `TimeZoneInfo.Local`, `TimeProvider.System`, the rollover service and `RecurrenceSummaryFormatter`; run the rollover before the notification reschedule), `src/Awaitick.Core/ViewModels/MainViewModel.cs`, `ViewModels/Items/CountdownViewModel.cs`, `Services/Countdowns/ICountdownsManager.cs`, `CountdownsManager.cs`
- Test: `tests/Awaitick.Core.Tests/Recurrence/CountdownRolloverServiceTests.cs`

**Interfaces:**
- Consumes: `RecurrenceCalculator.ResolveCurrent`, `GetCelebrationEnd`; `IDataService`; `ICountdownsDataService.UpdateCountdownAsync`; `IMessenger`; `TimeProvider`.
- Produces:

```csharp
public interface ICountdownRolloverService
{
	Task<int> RollOverAllAsync();                  // number of events moved
	Task<bool> RollOverAsync(string countdownId);  // false when missing, not recurring, or already current
	DateTimeOffset? GetRolloverTime(EventCountdown countdown); // celebration end of the shown occurrence; null for one-offs and finished series
}

// ICountdownsManager
DateTimeOffset? GetRolloverTime(EventCountdown countdown);
Task RollOverAsync(CountdownViewModel countdown);

// CountdownViewModel
public bool IsRecurring { get; }
public string? RecurrenceSummary { get; }   // RecurrenceSummaryFormatter.Current; null for one-offs
```

Give the rollover service the same DI lifetime as `ICountdownsDataService` (check its registration; it is resolved from the root provider at start-up, so it cannot depend on scoped services).

- [ ] **Step 1: Write the failing tests** with hand-written fakes (`FakeDataService : IDataService` backed by a list, `RecordingCountdownsDataService`, `WeakReferenceMessenger` instance, `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing` or a 5-line subclass):

```csharp
RollOverAll_MovesPassedRecurringEvent      // yearly 2026-12-24 18:00, celebration 1440, now 2026-12-26 -> saved TargetDateTime 2027-12-24 18:00, one UpdateCountdownAsync call, one CountdownUpdatedMessage with its id, returns 1
RollOverAll_LeavesEventInsideCelebration   // now 2026-12-25 12:00 -> nothing saved, returns 0
RollOverAll_LeavesOneOffsAlone             // passed one-off -> nothing saved
RollOverAll_CatchesUpAfterLongAbsence      // now 2029-06-01 -> 2029-12-24
RollOverAll_FinishedSeriesStaysOnLast      // COUNT=3 daily, all passed -> TargetDateTime = last occurrence, saved at most once, second call returns 0
RollOverAll_ContinuesWhenOneSaveFails      // first event's save throws -> second still moved, no exception escapes
RollOver_MissingIdReturnsFalse
GetRolloverTime_OneOffIsNull / RecurringIsCelebrationEnd
```

- [ ] **Step 2: Run, see them fail, implement the service.** Run: pass. Commit `feat: Roll repeating events over to the next occurrence`.

- [ ] **Step 3: Wire it in.**
  - `App.xaml.cs`: after `dataService.InitializeAsync()`, `await rollover.RollOverAllAsync()` inside try/catch that logs; then the existing notification block, with the `TargetDateTime > Now` filter removed (Task 8's planner decides what is schedulable).
  - `MainViewModel.ViewNavigatedTo`: call `RollOverAllAsync()` before loading countdowns.
  - `CountdownViewModel`: cache `_rolloverAt = _countdownsManager?.GetRolloverTime(model)` in the constructor and `UpdateModel`; in `UpdateBindings`, when `_rolloverAt` is set and `now >= _rolloverAt`, clear it and fire `_countdownsManager.RollOverAsync(this)` (once; failures logged in the manager). The existing `CountdownUpdatedMessage` handler then refreshes the tile. This also covers resume, as the timers tick again; if they turn out not to, add a `MainWindow.Activated` hook in `MainView`.
  - `MainViewModel.HandleCountdownUpdatedAsync`: after `UpdateModel`, re-sort the collection when the order by `TargetDateTime` changed (move the item; do not rebuild, so image containers survive).
  - Add `IsRecurring`/`RecurrenceSummary` to `CountdownViewModel` and raise them in `RefreshFromModel`.

- [ ] **Step 4: Build** desktop and windows heads; run tests. Expected: 0 errors, all pass.

- [ ] **Step 5: Commit** `feat: Roll over at start-up, on the main page and live`.

### Task 7: Editor view models

**Files:**
- Create: `src/Awaitick.Core/ViewModels/RecurrenceEditorViewModel.cs`, `CustomRecurrenceViewModel.cs`, `src/Awaitick.Core/Models/Recurrence/RepeatOption.cs`
- Modify: both `Resources.resw`
- Test: `tests/Awaitick.Core.Tests/ViewModels/RecurrenceEditorViewModelTests.cs`, `CustomRecurrenceViewModelTests.cs`

**Interfaces:**
- Produces:

```csharp
public enum RepeatOption { None, Daily, Weekly, Weekdays, Monthly, Yearly, MovingDate, Custom }
public sealed record RepeatChoice(RepeatOption Option, string Label);
public sealed record CelebrationChoice(int? Minutes, string Label, bool IsCustom = false);
public sealed record CalculatedDateChoice(CalculatedDate Date, string Label);

public partial class RecurrenceEditorViewModel : ObservableObject
{
	public RecurrenceEditorViewModel(RecurrenceCalculator calculator, RecurrenceSummaryFormatter formatter, IStringLocalizer localizer, TimeProvider timeProvider);

	public event EventHandler? ProRequired;            // raised when a non-Pro user picks a repeating option
	public event EventHandler? CustomRequested;        // raised when "Custom..." is picked; host shows the dialog and calls ApplyCustomRule / CancelCustom

	public bool HasProLicense { get; set; }
	public IReadOnlyList<RepeatChoice> RepeatChoices { get; }            // observable; labels rebuilt from the start date
	public RepeatChoice SelectedRepeatChoice { get; set; }               // observable
	public IReadOnlyList<CalculatedDateChoice> CalculatedDateChoices { get; }
	public CalculatedDateChoice? SelectedCalculatedDate { get; set; }    // observable
	public IReadOnlyList<CelebrationChoice> CelebrationChoices { get; }  // observable
	public CelebrationChoice SelectedCelebration { get; set; }           // observable
	public double CustomCelebrationValue { get; set; }                   // observable, 1-999
	public bool CustomCelebrationInDays { get; set; }                    // observable; false = hours
	public bool IsRepeating { get; }
	public bool IsMovingDate { get; }
	public bool IsCustomCelebration { get; }
	public string Summary { get; }                                       // empty when not repeating
	public IReadOnlyList<string> UpcomingOccurrences { get; }            // next 4, formatted "D" + short time in the current culture
	public RecurrenceRule? CurrentRule { get; }

	public void Load(EventCountdown countdown, bool hasProLicense);
	public void SetStart(DateTimeOffset date, TimeSpan time);            // from the editor's pickers
	public void ApplyCustomRule(RecurrenceRule rule);
	public void CancelCustom();                                          // back to the previous choice
	public void ApplyTo(EventCountdown countdown);                       // sets Recurrence, SeriesStart, CelebrationMinutes, TargetDateTime
}

public partial class CustomRecurrenceViewModel : ObservableObject
{
	public CustomRecurrenceViewModel(RecurrenceSummaryFormatter formatter, IStringLocalizer localizer);
	// observable: double Interval (1-99); RecurrenceFrequency Frequency; bool Monday..Sunday; MonthlyRecurrenceMode MonthlyMode;
	//             RecurrenceEndKind EndKind; DateTimeOffset UntilDate; double Count (1-999)
	public string DayOfMonthLabel { get; }     // "On day 15"
	public string NthWeekdayLabel { get; }     // "On the third Friday"
	public bool IsValid { get; }               // weekly needs at least one day
	public void Load(RecurrenceRule? rule, DateTimeOffset start);
	public RecurrenceRule ToRule();
}
```

Behaviour the tests pin (these are the spec's "calls made after the builder check"):

- Labels come from the start date: with start Fri 24 Dec 2027 the choices are "Doesn't repeat", "Every day", "Every week on Friday", "Every weekday (Mon-Fri)", "Every month on day 24", "Every year on 24 December", "A moving date (Easter...)", "Custom...". After `ApplyCustomRule`, the Custom entry's label is the rule's summary.
- `Load` of an existing repeating event selects the matching simple choice when the rule is one of them, otherwise Custom; start = the event's `TargetDateTime` (the occurrence being counted down to).
- `ApplyTo`, non-repeating: `Recurrence`, `SeriesStart`, `CelebrationMinutes` all null; `TargetDateTime` = picked date + time.
- `ApplyTo`, repeating: `TargetDateTime` = `ResolveCurrent(...)` at "now". `SeriesStart` is replaced by the picked date and time **only if** the date, time or serialized rule differ from what was loaded; otherwise the loaded `SeriesStart` is kept (so "after N times" keeps counting).
- A start in the past is fine: yearly from 3 March 1990 at "now" 2026-12-15 gives `TargetDateTime` 2027-03-03.
- Moving date: `SetStart`'s date is ignored for the rule; the time is kept; `SeriesStart` = today (from `TimeProvider`) at the picked time.
- Celebration choices: 1 hour (60), the rest of the day (-1), 1 day (1440, default for a new repeating event), 3 days (4320), 1 week (10080), Custom. Choices whose length is ≥ the gap between the next two occurrences are left out (a daily event offers only "1 hour", "the rest of the day" and Custom); if the selected one disappears, the longest remaining fixed choice is selected. Custom hours/days are capped the same way on `ApplyTo`.
- Pro: with `HasProLicense == false`, selecting any repeating option raises `ProRequired` once and the selection returns to what it was. An event loaded **already repeating** keeps its rule, shows it, and `ApplyTo` writes it back unchanged.
- Series already over at save time (`FREQ=DAILY;COUNT=3` from a month ago): `ApplyTo` does not throw, `TargetDateTime` = the last occurrence, `UpcomingOccurrences` is empty.
- `CustomRecurrenceViewModel.Load(null, Fri 15 Jan 2027)`: weekly, interval 1, Friday ticked, `NthWeekdayLabel` "On the third Friday", `DayOfMonthLabel` "On day 15". For 29 Jan 2027 the nth label is "On the last Friday" and `ToRule()` in that mode gives `BYDAY=-1FR`. Unticking every weekday makes `IsValid` false. `ToRule()` → `Load(rule, start)` → `ToRule()` is stable for each frequency and end kind.

- [ ] **Step 1: Write the failing tests**, one test per bullet above, using `ReswStringLocalizer("en-US")`, Prague, and a fake `TimeProvider` at 2026-12-15 10:00.
- [ ] **Step 2: Run, see them fail, implement both view models and add the strings** (`Repeat_None`, `Repeat_Daily`, `Repeat_Weekly`, `Repeat_Weekdays`, `Repeat_Monthly`, `Repeat_Yearly`, `Repeat_MovingDate`, `Repeat_Custom`, `Celebration_OneHour`, `Celebration_RestOfDay`, `Celebration_OneDay`, `Celebration_ThreeDays`, `Celebration_OneWeek`, `Celebration_Custom`, `CustomRecurrence_OnDay`, `CustomRecurrence_OnThe`; Czech alongside). Run: pass.
- [ ] **Step 3: Commit** `feat: Add editor logic for repeat and celebration`.

### Task 8: Notifications look-ahead and Android boot

**Files:**
- Create: `src/Awaitick.Core/Services/ScheduledNotification/NotificationOccurrencePlanner.cs`
- Modify: `NotificationConstants.cs`, `src/Awaitick/Services/ScheduledNotification/ScheduledNotificationService.{Windows,Android,iOS}.cs`, `src/Awaitick/Platforms/Android/BootReceiver.cs`, `SqliteDataService.cs`
- Test: `tests/Awaitick.Core.Tests/Notifications/NotificationOccurrencePlannerTests.cs`

**Interfaces:**
- Produces:

```csharp
// NotificationConstants
public const int RecurringLookAheadCount = 3;
public static int GetStableId(string countdownId, int slot);   // slot 0 == GetStableId(countdownId), so alarms set by the shipped version are still found
public static string GetSlotIdentifier(string countdownId, int slot); // slot 0 == countdownId; else $"{countdownId}#{slot}"

public static class NotificationOccurrencePlanner
{
	// Times to schedule, slot = index. One-off: [TargetDateTime] if far enough ahead, else empty.
	// Recurring: the next RecurringLookAheadCount occurrences after now, computed from the rule (not from TargetDateTime).
	public static IReadOnlyList<DateTimeOffset> GetTimes(EventCountdown countdown, DateTimeOffset now, TimeZoneInfo timeZone);
}

// SqliteDataService
public static Task<List<EventCountdown>> ReadAllAsync(string databasePath);  // no service instance or DI needed
```

- [ ] **Step 1: Write the failing tests:** one-off in the future → one time; one-off in the past, or less than `MinimumFutureSecondsForScheduling` ahead → empty; yearly → three consecutive years; recurring event whose `TargetDateTime` is stale (in the past) → still the next three from now; `COUNT` series with one occurrence left → one time; `GetStableId(id, 0) == GetStableId(id)` and slots 0-2 are distinct for 1,000 random GUIDs; `GetSlotIdentifier(id, 0) == id`.
- [ ] **Step 2: Run, see them fail, implement.** Run: pass. Commit `feat: Plan notification times for repeating events`.
- [ ] **Step 3: Use the planner in each platform service.** `ScheduleCountdownNotification` schedules every planned time in its slot; `UnscheduleCountdownNotification` cancels slots 0 to `RecurringLookAheadCount - 1` whatever the event looks like now; `RescheduleAllNotificationsAsync` no longer filters on `TargetDateTime`; `SuppressCountdownNotification` keeps acting on slot 0 only. Windows: the scheduled toast `Id` for slot n > 0 is the slot-0 id with its last character replaced by the slot digit (15-character limit). The notification payload (countdown id, name, message) is the same for every slot, so tapping one still opens the event.
- [ ] **Step 4: Fix `BootReceiver`.** Read events with `SqliteDataService.ReadAllAsync` from the same file the app uses (first confirm on a device or emulator that `ApplicationData.Current.LocalFolder.Path` equals `Environment.GetFolderPath(SpecialFolder.LocalApplicationData)` on Android; if not, use the Android `Context.FilesDir`-based path that matches), then schedule with the planner and the slot ids. Share the alarm-setting code with the Android service instead of keeping two copies. Update `mz-issues/awaitick--android-bootreceiver-reads-legacy-json-not-sqlite.md` to `status: fixed`.
- [ ] **Step 5: Build** windows, android and desktop heads (iOS is covered by CI). Expected: 0 errors.
- [ ] **Step 6: Commit** `feat: Schedule notifications three occurrences ahead` and `fix: Android boot receiver reads the SQLite database`.

### Task 9: Presets

**Files:**
- Modify: `src/Awaitick.Core/Models/Presets/EventPreset.cs`, `EasterEventPreset.cs`, `ViewModels/CountdownEditorViewModel.cs` (the `preset.Create()` call)
- Test: `tests/Awaitick.Core.Tests/Presets/EventPresetTests.cs`

**Interfaces:**
- Produces: `protected virtual RecurrenceRule GetRecurrence()` (base: yearly; Easter: yearly + `CalculatedDate.EasterSunday`) and `public EventCountdown Create(bool repeating = false)`; when `repeating`, sets `Recurrence`, `SeriesStart = TargetDateTime`, `CelebrationMinutes = RecurrenceCalculator.DefaultCelebrationMinutes`.

`EventPreset.Create` reads strings through `Localizer.Instance` (service locator), so the tests exercise `GetRecurrence`/the date through a small internal seam (`internal EventCountdown CreateCore(string name, string celebrationMessage, bool repeating)`), not `Create` itself.

- [ ] **Step 1: Write the failing tests:** every preset in `EventPresets.Presets` with `repeating: true` yields a rule whose first occurrence at or after now equals the preset's `TargetDateTime`; Easter's `TargetDateTime` date equals `CalculatedDates.Get(EasterSunday, year)` for the right year; `repeating: false` leaves all three fields null.
- [ ] **Step 2: Run, see them fail, implement.** `EasterEventPreset` drops its private algorithm and uses `CalculatedDates`. The editor passes `HasProLicense`; `OnboardingViewModel` and `SettingsViewModel` keep `Create()` (one-offs, as today). Run: pass.
- [ ] **Step 3: Commit** `feat: Presets repeat for Pro users`.

### Task 10: Editor UI

**Files:**
- Create: `src/Awaitick.Core/Dialogs/CustomRecurrenceDialog.xaml`, `.xaml.cs`
- Modify: `src/Awaitick/Views/CountdownEditorView.xaml`, `.xaml.cs`, `src/Awaitick.Core/ViewModels/CountdownEditorViewModel.cs`, `src/Awaitick/App.xaml.cs` (register the two view models as transient), both `Resources.resw`

**Interfaces:**
- Consumes: Task 7 view models.
- Produces: `CountdownEditorViewModel.Recurrence` (`RecurrenceEditorViewModel`, constructor-injected).

- [ ] **Step 1: Look up controls first** with `winui-search.exe search "SettingsCard ComboBox" "ContentDialog form" "ToggleButton group weekdays" "NumberBox spin" "RadioButtons"` and `get` the best ids.
- [ ] **Step 2: Wire the view model.** `ViewNavigatedTo`: `Recurrence.Load(_editedEventCountdown, HasProLicense)` after `LoadEditedCountdownAsync`. `OnDateChanged`/`OnTimeChanged`: `Recurrence.SetStart(Date, Time)`. `SetCountdownProperties`: after setting `TargetDateTime`, call `Recurrence.ApplyTo(eventCountdown)` (so the sample preview also reflects it). `ProRequired` → the existing `ProOnlyFeatureDialog` through `_dialogService` (same as custom backgrounds; my call instead of navigating to the Get Pro page). `CustomRequested` → show `CustomRecurrenceDialog` with `XamlRoot` from `_xamlRootProvider`; Primary → `ApplyCustomRule(dialog.ViewModel.ToRule())`, otherwise `CancelCustom()`. Unsubscribe in the existing navigated-from path.
- [ ] **Step 3: XAML, in the editor's existing card list, right after the Time card:**
  - **Repeat** `SettingsCard` (`x:Uid="RepeatCard"`, header "Repeat", `Description` bound to `Recurrence.Summary`, repeat glyph `&#xE8EE;` as `HeaderIcon`), content: the gold Pro icon used by the background image card (shown when `!HasProLicense`) and a `ComboBox` (`MinWidth="240"`, `ItemsSource`/`SelectedItem` `x:Bind` `TwoWay`, `DisplayMemberPath="Label"`, `AutomationProperties.AutomationId="RepeatComboBox"`).
  - The **Date** card's `CalendarDatePicker` is collapsed and a `ComboBox` of `CalculatedDateChoices` is shown instead when `Recurrence.IsMovingDate`.
  - Under the Repeat card, visible when `IsRepeating`: a caption "Next" and an `ItemsRepeater` of `UpcomingOccurrences` as small chips (`CardBackgroundFillColorDefaultBrush`, `CardStrokeColorDefaultBrush`, `ControlCornerRadius`, `Padding="8,4"`, `CaptionTextBlockStyle`), wrapping.
  - **Show celebration for** `SettingsCard` (`x:Uid="CelebrationDurationCard"`), visible when `IsRepeating`: `ComboBox` of `CelebrationChoices`; when `IsCustomCelebration`, a `NumberBox` (`Minimum="1" Maximum="999" SpinButtonPlacementMode="Inline"`) plus a two-item `ComboBox` hours/days.
  - Visibility through `x:Bind` to bool properties with `Mode=OneWay` (function bindings, no converters).
- [ ] **Step 4: `CustomRecurrenceDialog`** (`ContentDialog`, title "Custom repeat", Primary "Done", Close "Cancel", `DefaultButton="Primary"`, `IsPrimaryButtonEnabled` bound to `IsValid`). Rows, 12px apart: "Repeat every" `NumberBox` (1-99) + unit `ComboBox`; weekly: seven `ToggleButton`s Monday-first showing the culture's shortest day names, each with `AutomationProperties.Name` = full day name; monthly: `RadioButtons` with `DayOfMonthLabel` / `NthWeekdayLabel`; "Ends" `RadioButtons` Never / On date (+ `CalendarDatePicker`) / After (+ `NumberBox` 1-999 + "times"). Follow `ColorPickerDialog.xaml` for how dialogs in Core are declared and styled.
- [ ] **Step 5: Strings** for every header, label and automation name, en-US and cs-CZ.
- [ ] **Step 6: Build** windows and desktop heads. Expected: 0 errors. Run tests: pass.
- [ ] **Step 7: Run the app** (Windows head, sandbox via `winapp run --on sandbox --detach` where it works) and walk through: add event → each Repeat choice → summary and next dates update; Custom dialog round-trip; moving date; celebration choices shrink for a daily event; save; reopen in edit mode shows the same choices; non-Pro path shows the Pro dialog and stays on "Doesn't repeat". Fix what is off.
- [ ] **Step 8: Commit** `feat: Repeat and celebration settings in the editor`.

### Task 11: Repeat badge on tiles and detail

**Files:**
- Modify: `src/Awaitick/Controls/EventCountdownDisplayControl.xaml` (and the detail view if it does not reuse the control), both `Resources.resw`

- [ ] **Step 1:** Add a small badge (repeat glyph `&#xE8EE;` at 12px + `RecurrenceSummary` in `CaptionTextBlockStyle`, `TextTrimming="CharacterEllipsis"`, `MaxLines="1"`), visible when `IsRecurring`, placed with the date line so it inherits the tile's text theme. `AutomationProperties.Name` = "Repeats: {summary}" (`Recurrence_Badge_AutomationName`). Check it at the smallest tile size the main page produces; hide the text and keep the glyph (with tooltip) if it does not fit.
- [ ] **Step 2: Build** windows and desktop, run, check a repeating and a one-off tile side by side in light and dark text themes.
- [ ] **Step 3: Commit** `feat: Show a repeat badge on repeating events`.

### Task 12: End-to-end check and pull request

- [ ] **Step 1: Upgrade drill.** Install/run the build from `main`, create three events (one past, two future, one with a custom image), close. Run this branch against the same data folder. Expected: identical list, dates and images; no repeat badge anywhere; notifications still scheduled.
- [ ] **Step 2: Live rollover drill.** Create a daily event two minutes ahead with a Custom celebration… the shortest offered is 1 hour, so for the drill temporarily set the row's `CelebrationMinutes` to 1 in the database (or use a debug-only hook) and watch: countdown → celebration → countdown for tomorrow, tile re-sorts, no restart needed. Then restart the app after a simulated long absence (move `TargetDateTime` and `SeriesStart` back a month in the database) and check it lands on the right occurrence.
- [ ] **Step 3: Build every head** that builds locally (windows, desktop, android, browserwasm); `dotnet test`. Expected: 0 errors, all tests pass.
- [ ] **Step 4: Screenshots** for the PR: editor before/after, each Repeat state, Custom dialog, tile badge. Sandbox or window-only capture; look at every image before attaching; nothing but the app in frame.
- [ ] **Step 5: Docs.** Update `CLAUDE.md` (data layer is SQLite, tests exist and how to run them, recurrence overview in two or three lines).
- [ ] **Step 6: Push and open the PR** against `main` with the description covering: what it does, migration safety (and the test proving it), the calls made on Martin's behalf (from the spec, plus `WeekdayOrdinal`, filtered celebration choices, Pro dialog instead of Get Pro page), what was and was not verified on each platform, and the screenshots. Note that it supersedes nothing in #497 but adds the same test project, to be reconciled.
