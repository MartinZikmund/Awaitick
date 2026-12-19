using Awaitick.Core.Models.Presets;
using Awaitick.Core.Models.Recurrence;

namespace Awaitick.Core.Tests.Presets;

[TestClass]
public class WelcomeIdeasTests
{
	private static DateTimeOffset Local(int year, int month, int day, int hour = 12)
	{
		var time = new DateTime(year, month, day, hour, 0, 0);
		return new DateTimeOffset(time, TimeZoneInfo.Local.GetUtcOffset(time));
	}

	private static string[] Keys(DateTimeOffset now) => WelcomeIdeas.Get(now).Select(i => i.Preset.Key).ToArray();

	[TestMethod]
	public void TheIdeasAreBirthdayTripAndTheNextHolidays() =>
		CollectionAssert.AreEqual(
			new[] { "Birthday", "Trip", "Christmas", "NewYearsEve", "NewYear", "ValentinesDay" },
			Keys(Local(2026, 12, 17)));

	[TestMethod]
	public void TheHolidaysFollowTheSeason() =>
		CollectionAssert.AreEqual(
			new[] { "Birthday", "Trip", "Halloween", "AllSaintsDay", "Christmas", "NewYearsEve" },
			Keys(Local(2026, 6, 10)));

	[TestMethod]
	public void HolidaysCountDownToTheirNextDate()
	{
		var now = Local(2026, 12, 17);

		var dates = WelcomeIdeas.Get(now).Where(i => i.Date is not null).Select(i => i.Date!.Value.Date).ToArray();

		CollectionAssert.AreEqual(
			new[] { new DateTime(2026, 12, 25), new DateTime(2026, 12, 31), new DateTime(2027, 1, 1), new DateTime(2027, 2, 14) },
			dates);
	}

	[TestMethod]
	public void NationalHolidaysAreLeftOut()
	{
		foreach (var now in new[] { Local(2026, 1, 2), Local(2026, 6, 20), Local(2026, 8, 10), Local(2026, 12, 17) })
		{
			Assert.IsFalse(WelcomeIdeas.Get(now).Any(i => i.Preset.Category == EventCategory.NationalHoliday), now.ToString());
		}
	}

	[TestMethod]
	public void PersonalIdeasHaveNoDate()
	{
		var ideas = WelcomeIdeas.Get(Local(2026, 12, 17));

		Assert.IsNull(ideas[0].Date);
		Assert.IsNull(ideas[1].Date);
		Assert.IsTrue(ideas.Skip(2).All(i => i.Date is not null));
	}

	[TestMethod]
	public void BirthdayRepeatsYearlyOnlyWithPro()
	{
		var birthday = EventPresets.GetByKey("Birthday")!;

		Assert.IsNull(birthday.CreateCore("Birthday", "Yay").Recurrence);

		var pro = birthday.CreateCore("Birthday", "Yay", repeating: true);
		Assert.AreEqual(RecurrenceFrequency.Yearly, pro.Recurrence?.Frequency);
		Assert.IsNotNull(pro.SeriesStart);
	}

	[TestMethod]
	public void ATripNeverRepeats() =>
		Assert.IsNull(EventPresets.GetByKey("Trip")!.CreateCore("Trip", "Bon voyage", repeating: true).Recurrence);

	[TestMethod]
	public void PersonalIdeasStartTomorrow()
	{
		var countdown = EventPresets.GetByKey("Trip")!.CreateCore("Trip", "Bon voyage");

		Assert.IsGreaterThan(DateTimeOffset.Now, countdown.TargetDateTime);
		Assert.IsLessThan(DateTimeOffset.Now.AddDays(2), countdown.TargetDateTime);
	}

	[TestMethod]
	[DataRow("Birthday", "AprilFoolsDay")]
	[DataRow("Trip", "Plane")]
	public void PersonalIdeasUseTheirOwnPhotos(string key, string photo)
	{
		var uri = EventPresets.GetByKey(key)!.BackgroundImageUri;

		Assert.AreEqual($"ms-appx:///Assets/EventBackgrounds/{photo}.jpg", uri.ToString());
		Assert.IsTrue(File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", "EventBackgrounds", $"{photo}.jpg")));
	}

	[TestMethod]
	public void PersonalIdeasAreNotInTheGallery() =>
		Assert.IsFalse(EventPresets.Presets.Any(p => p.Key is "Birthday" or "Trip"));
}
