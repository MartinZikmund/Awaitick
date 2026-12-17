using Awaitick.Core.Models;
using Awaitick.Core.Models.Display;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.Recurrence;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;
using static Awaitick.Core.Tests.Helpers.TestTime;

namespace Awaitick.Core.Tests.Data;

// ResetPool closes every pooled connection, so these must not overlap.
[TestClass]
[DoNotParallelize]
public class SqliteMigrationTests
{
	// The table exactly as the first SQLite release (f2bf0d8) created it.
	[Table("EventCountdowns")]
	private sealed class ShippedEntity
	{
		[PrimaryKey]
		public string Id { get; set; } = string.Empty;

		public string Name { get; set; } = string.Empty;

		public string CelebrationMessage { get; set; } = string.Empty;

		public DateTimeOffset TargetDateTime { get; set; }

		public string? BackgroundImageUri { get; set; }

		public int TextTheme { get; set; }

		public double BackgroundImageOpacity { get; set; }

		public string BackgroundColor { get; set; } = string.Empty;
	}

	// The table as the recurring events release created it, before the look columns.
	[Table("EventCountdowns")]
	private sealed class RecurringVersionEntity
	{
		[PrimaryKey]
		public string Id { get; set; } = string.Empty;

		public string Name { get; set; } = string.Empty;

		public string CelebrationMessage { get; set; } = string.Empty;

		public DateTimeOffset TargetDateTime { get; set; }

		public string? BackgroundImageUri { get; set; }

		public int TextTheme { get; set; }

		public double BackgroundImageOpacity { get; set; }

		public double? BackgroundImageVerticalPosition { get; set; }

		public string BackgroundColor { get; set; } = string.Empty;

		public string? RecurrenceRule { get; set; }

		public DateTime? SeriesStart { get; set; }

		public int? CelebrationMinutes { get; set; }
	}

	private string _databasePath = "";

	[TestInitialize]
	public void CreateShippedDatabase()
	{
		_databasePath = Path.Combine(Path.GetTempPath(), $"awaitick-test-{Guid.NewGuid():N}.db");

		using SQLiteConnection connection = new(_databasePath);
		connection.CreateTable<ShippedEntity>();
		connection.Insert(new ShippedEntity
		{
			Id = "past",
			Name = "Moon landing",
			CelebrationMessage = "One small step",
			TargetDateTime = P(2020, 7, 20, 20, 17),
			BackgroundImageUri = "ms-appx:///Assets/EventBackgrounds/NewYear.jpg",
			TextTheme = (int)TextTheme.Light,
			BackgroundImageOpacity = 0.6,
			BackgroundColor = "#FF102030",
		});
		connection.Insert(new ShippedEntity
		{
			Id = "future",
			Name = "Holiday",
			CelebrationMessage = "Off we go",
			TargetDateTime = P(2030, 7, 1, 8, 0),
			BackgroundImageUri = null,
			TextTheme = (int)TextTheme.Dark,
			BackgroundImageOpacity = 0.8,
			BackgroundColor = "#00FFFFFF",
		});
	}

	[TestCleanup]
	public void DeleteDatabase()
	{
		SQLiteAsyncConnection.ResetPool();
		File.Delete(_databasePath);
	}

	private async Task<SqliteDataService> OpenAsync()
	{
		SqliteDataService service = new(NullLogger<SqliteDataService>.Instance);
		await service.InitializeAsync(_databasePath);
		return service;
	}

	[TestMethod]
	public async Task ShippedDatabaseOpensUnchanged()
	{
		var service = await OpenAsync();

		var countdowns = await service.GetCountdownsAsync();

		Assert.AreEqual(2, countdowns.Count);
		var past = countdowns.Single(c => c.Id == "past");
		Assert.AreEqual("Moon landing", past.Name);
		Assert.AreEqual("One small step", past.CelebrationMessage);
		Assert.AreEqual(P(2020, 7, 20, 20, 17), past.TargetDateTime);
		Assert.AreEqual(new Uri("ms-appx:///Assets/EventBackgrounds/NewYear.jpg"), past.BackgroundImageUri);
		Assert.AreEqual(TextTheme.Light, past.TextTheme);
		Assert.AreEqual(0.6, past.BackgroundImageOpacity);
		Assert.AreEqual(0.5, past.BackgroundImageVerticalPosition);
		Assert.AreEqual("#FF102030", past.BackgroundColor);

		var future = countdowns.Single(c => c.Id == "future");
		Assert.AreEqual("Holiday", future.Name);
		Assert.AreEqual(P(2030, 7, 1, 8, 0), future.TargetDateTime);
		Assert.IsNull(future.BackgroundImageUri);
		Assert.AreEqual(TextTheme.Dark, future.TextTheme);

		foreach (var countdown in countdowns)
		{
			Assert.IsNull(countdown.Recurrence);
			Assert.IsNull(countdown.SeriesStart);
			Assert.IsNull(countdown.CelebrationMinutes);
			Assert.IsFalse(countdown.IsRecurring);
		}
	}

	[TestMethod]
	public async Task SavingTheOrderLeavesTheRestOfTheRowAlone()
	{
		var service = await OpenAsync();
		var edited = (await service.GetCountdownAsync("past"))!;
		edited.Name = "Apollo";
		await service.UpdateCountdownAsync(edited);

		await service.UpdateMyOrderAsync(["future", "past"]);

		var past = (await service.GetCountdownAsync("past"))!;
		Assert.AreEqual("Apollo", past.Name);
		Assert.AreEqual(1, past.MyOrder);
		Assert.AreEqual(0, (await service.GetCountdownAsync("future"))!.MyOrder);
	}

	[TestMethod]
	public async Task DatesComeBackInLocalTime()
	{
		var service = await OpenAsync();

		var future = (await service.GetCountdownAsync("future"))!;

		Assert.AreEqual(TimeZoneInfo.Local.GetUtcOffset(future.TargetDateTime), future.TargetDateTime.Offset);
		Assert.AreEqual(P(2030, 7, 1, 8, 0), future.TargetDateTime);
	}

	[TestMethod]
	public async Task RecurrenceIsSavedNextToUntouchedRows()
	{
		var service = await OpenAsync();
		var future = (await service.GetCountdownAsync("future"))!;
		future.Recurrence = Rule("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY");
		future.SeriesStart = P(2030, 7, 1, 8, 0);
		future.CelebrationMinutes = RecurrenceCalculator.RestOfDay;
		await service.UpdateCountdownAsync(future);

		var reopened = await OpenAsync();
		var saved = (await reopened.GetCountdownAsync("future"))!;
		var untouched = (await reopened.GetCountdownAsync("past"))!;

		Assert.AreEqual("FREQ=YEARLY;X-AWAITICK-DATE=EASTER_SUNDAY", RecurrenceRuleSerializer.Serialize(saved.Recurrence!));
		// The series start is a wall-clock time: it must read 08:00 whatever zone the device is in.
		Assert.AreEqual(new DateTime(2030, 7, 1, 8, 0, 0), saved.SeriesStart!.Value.DateTime);
		Assert.AreEqual(RecurrenceCalculator.RestOfDay, saved.CelebrationMinutes);
		Assert.IsNull(untouched.Recurrence);
		Assert.AreEqual(P(2020, 7, 20, 20, 17), untouched.TargetDateTime);
	}

	[TestMethod]
	public async Task ReadAllNeedsNoService()
	{
		await OpenAsync();
		SQLiteAsyncConnection.ResetPool();

		var countdowns = SqliteDataService.ReadAll(_databasePath);

		Assert.AreEqual(2, countdowns.Count);
	}

	[TestMethod]
	public void ReadAllOfMissingDatabaseIsEmpty()
	{
		var missing = Path.Combine(Path.GetTempPath(), $"awaitick-missing-{Guid.NewGuid():N}.db");

		Assert.AreEqual(0, SqliteDataService.ReadAll(missing).Count);
		Assert.IsFalse(File.Exists(missing));
	}

	[TestMethod]
	public async Task RecurringVersionDatabaseGetsTheClassicLook()
	{
		var path = Path.Combine(Path.GetTempPath(), $"awaitick-test-{Guid.NewGuid():N}.db");
		try
		{
			using (SQLiteConnection connection = new(path))
			{
				connection.CreateTable<RecurringVersionEntity>();
				connection.Insert(new RecurringVersionEntity
				{
					Id = "oneoff",
					Name = "Holiday",
					CelebrationMessage = "Off we go",
					TargetDateTime = P(2030, 7, 1, 8, 0),
					BackgroundImageOpacity = 0.7,
					BackgroundImageVerticalPosition = 0.25,
					BackgroundColor = "#FF102030",
				});
				connection.Insert(new RecurringVersionEntity
				{
					Id = "repeating",
					Name = "Friday",
					CelebrationMessage = "Weekend!",
					TargetDateTime = P(2030, 1, 4, 17, 0),
					BackgroundColor = "#00000000",
					RecurrenceRule = "FREQ=WEEKLY;BYDAY=FR",
					SeriesStart = new DateTime(2030, 1, 4, 17, 0, 0),
					CelebrationMinutes = 60,
				});
			}

			SqliteDataService service = new(NullLogger<SqliteDataService>.Instance);
			await service.InitializeAsync(path);
			var countdowns = await service.GetCountdownsAsync();

			var oneOff = countdowns.Single(c => c.Id == "oneoff");
			Assert.AreEqual("Holiday", oneOff.Name);
			Assert.AreEqual("Off we go", oneOff.CelebrationMessage);
			Assert.AreEqual(P(2030, 7, 1, 8, 0), oneOff.TargetDateTime);
			Assert.AreEqual(0.7, oneOff.BackgroundImageOpacity);
			Assert.AreEqual(0.25, oneOff.BackgroundImageVerticalPosition);
			Assert.AreEqual("#FF102030", oneOff.BackgroundColor);
			Assert.IsFalse(oneOff.IsRecurring);

			var repeating = countdowns.Single(c => c.Id == "repeating");
			Assert.AreEqual("FREQ=WEEKLY;BYDAY=FR", RecurrenceRuleSerializer.Serialize(repeating.Recurrence!));
			Assert.AreEqual(new DateTime(2030, 1, 4, 17, 0, 0), repeating.SeriesStart!.Value.DateTime);
			Assert.AreEqual(60, repeating.CelebrationMinutes);

			foreach (var countdown in countdowns)
			{
				Assert.AreEqual(CountdownLayout.Classic, countdown.Layout);
				Assert.AreEqual(CountdownFont.Thin, countdown.Font);
				Assert.AreEqual(PhotoMovement.Drift, countdown.Movement);
				Assert.AreEqual(CelebrationEffect.Confetti, countdown.Effect);
				Assert.IsNull(countdown.MyOrder);
			}
		}
		finally
		{
			SQLiteAsyncConnection.ResetPool();
			File.Delete(path);
		}
	}
}
