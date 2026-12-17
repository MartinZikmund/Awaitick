using Awaitick.Core.Models;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.Tests.Helpers;

namespace Awaitick.Core.Tests.Notifications;

[TestClass]
public class ShownEventNotificationsTests
{
	private static readonly TimeSpan _wait = TimeSpan.FromSeconds(1);

	private readonly RecordingNotificationService _service = new();
	private readonly FakeAppPreferences _preferences = new();
	private readonly ManualTimeProvider _time = new();
	private readonly ShownEventNotifications _shown;

	public ShownEventNotificationsTests() => _shown = new(_service, _preferences, _time);

	private static EventCountdown Event(string id) => new() { Id = id };

	[TestMethod]
	public void NothingIsTouchedWhenNotificationsAreOff()
	{
		_preferences.NotificationsEnabled = false;

		_shown.Show(Event("a"));
		_time.Advance(_wait);
		_shown.Show(null);
		_time.Advance(_wait);

		CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
	}

	[TestMethod]
	public void NothingIsTouchedWithoutPermission()
	{
		_service.HasPermission = false;

		_shown.Show(Event("a"));
		_time.Advance(_wait);

		CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
	}

	[TestMethod]
	public void OnlyTheEventStayedOnIsSilenced()
	{
		foreach (var id in new[] { "a", "b", "c", "d", "e" })
		{
			_shown.Show(Event(id));
			_time.Advance(TimeSpan.FromMilliseconds(100));
		}

		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress e" }, _service.Calls);
	}

	[TestMethod]
	public void NothingIsSilencedBeforeTheWaitIsOver()
	{
		_shown.Show(Event("a"));
		_time.Advance(TimeSpan.FromMilliseconds(900));

		CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
	}

	[TestMethod]
	public void AnotherEventReleasesTheFirst()
	{
		_shown.Show(Event("a"));
		_time.Advance(_wait);
		_shown.Show(Event("b"));
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a", "unsuppress", "suppress b" }, _service.Calls);
	}

	[TestMethod]
	public void ShowingNothingReleasesTheEventWithinTheWait()
	{
		_shown.Show(Event("a"));
		_time.Advance(_wait);
		_shown.Show(null);
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a", "unsuppress" }, _service.Calls);
	}

	[TestMethod]
	public void AnInactiveWindowSilencesNothing()
	{
		_shown.SetWindowActive(false);

		_shown.Show(Event("a"));
		_time.Advance(_wait);

		CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
	}

	[TestMethod]
	public void LeavingTheWindowReleasesTheEvent()
	{
		_shown.Show(Event("a"));
		_time.Advance(_wait);
		_shown.SetWindowActive(false);
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a", "unsuppress" }, _service.Calls);
	}

	[TestMethod]
	public void ComingBackSilencesTheEventAgain()
	{
		_shown.SetWindowActive(false);
		_shown.Show(Event("a"));
		_shown.SetWindowActive(true);
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a" }, _service.Calls);
	}

	[TestMethod]
	public void ShowingTheSameEventAgainDoesNothing()
	{
		_shown.Show(Event("a"));
		_time.Advance(_wait);
		_shown.Show(Event("a"));
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a" }, _service.Calls);
	}

	[TestMethod]
	public void SwitchingNotificationsOffMeanwhileSchedulesNothing()
	{
		_shown.Show(Event("a"));
		_preferences.NotificationsEnabled = false;
		_time.Advance(_wait);

		CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
	}

	[TestMethod]
	public void AFailingServiceDoesNotEscapeTheTimer()
	{
		FailingService failing = new();
		ShownEventNotifications shown = new(failing, _preferences, _time);

		shown.Show(Event("a"));
		_time.Advance(_wait);

		Assert.AreEqual(1, failing.Attempts);
	}

	private sealed class FailingService : IScheduledNotificationService
	{
		public int Attempts { get; private set; }

		public bool HasPermission => true;

		public void SuppressCountdownNotification(EventCountdown eventCountdown)
		{
			Attempts++;
			throw new InvalidOperationException();
		}

		public void ScheduleCountdownNotification(EventCountdown eventCountdown) { }

		public void UnscheduleCountdownNotification(EventCountdown eventCountdown) { }

		public void UnSuppressAllCountdownNotifications() { }

		public Task<bool> RequestPermissionAsync() => Task.FromResult(true);

		public Task RescheduleAllNotificationsAsync(IEnumerable<EventCountdown> countdowns) => Task.CompletedTask;

		public Task OpenNotificationSettingsAsync() => Task.CompletedTask;
	}
}
