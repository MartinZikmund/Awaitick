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

	public ShownEventNotificationsTests()
	{
		_shown = new(_service, _preferences, _time);

		// The first Show clears what an earlier run left silenced; the tests below start after that.
		_shown.Show(null);
		_service.Calls.Clear();
	}

	private static EventCountdown Event(string id) => new() { Id = id, TargetDateTime = new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero) };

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
	public void AnEditedEventIsSilencedWithItsNewDate()
	{
		_shown.Show(Event("a"));
		EventCountdown edited = new() { Id = "a", TargetDateTime = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero) };
		_shown.Show(edited);
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a" }, _service.Calls);
		Assert.AreSame(edited, _service.LastSuppressed);
	}

	[TestMethod]
	public void ASilencedEventIsSilencedAgainAfterItsDateChanged()
	{
		_shown.Show(Event("a"));
		_time.Advance(_wait);
		EventCountdown rolledOver = new() { Id = "a", TargetDateTime = new DateTimeOffset(2027, 12, 25, 0, 0, 0, TimeSpan.Zero) };

		_shown.Show(rolledOver);
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "suppress a", "suppress a" }, _service.Calls);
		Assert.AreSame(rolledOver, _service.LastSuppressed);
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

	[TestMethod]
	public void SwitchedOffWhileSilencedStillReleasesTheEvent()
	{
		_shown.Show(Event("a"));
		_time.Advance(_wait);
		_preferences.NotificationsEnabled = false;
		_shown.Show(null);

		CollectionAssert.AreEqual(new[] { "suppress a", "unsuppress" }, _service.Calls);
	}

	[TestMethod]
	public void TheServiceIsCalledOnTheCallingContext()
	{
		RecordingContext context = new();
		RunWith(context, () =>
		{
			_shown.Show(Event("a"));
			_time.Advance(_wait);

			CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
			context.RunPosted();
			CollectionAssert.AreEqual(new[] { "suppress a" }, _service.Calls);
		});
	}

	[TestMethod]
	public void ARunThatWasPostedBeforeAnotherEventWasShownDoesNothing()
	{
		RecordingContext context = new();
		RunWith(context, () =>
		{
			_shown.Show(Event("a"));
			_time.Advance(_wait);
			_shown.Show(Event("b"));
			context.RunPosted();

			CollectionAssert.AreEqual(Array.Empty<string>(), _service.Calls);
			_time.Advance(_wait);
			context.RunPosted();
			CollectionAssert.AreEqual(new[] { "suppress b" }, _service.Calls);
		});
	}

	private static void RunWith(SynchronizationContext context, Action action)
	{
		var previous = SynchronizationContext.Current;
		SynchronizationContext.SetSynchronizationContext(context);
		try
		{
			action();
		}
		finally
		{
			SynchronizationContext.SetSynchronizationContext(previous);
		}
	}

	private sealed class RecordingContext : SynchronizationContext
	{
		private readonly Queue<(SendOrPostCallback Callback, object? State)> _posted = new();

		public override void Post(SendOrPostCallback d, object? state) => _posted.Enqueue((d, state));

		public void RunPosted()
		{
			while (_posted.TryDequeue(out var work))
			{
				work.Callback(work.State);
			}
		}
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

	[TestMethod]
	public void TheFirstShowClearsToastsAnEarlierRunLeftSilenced()
	{
		RecordingNotificationService service = new();
		ShownEventNotifications fresh = new(service, _preferences, _time);

		fresh.Show(Event("a"));
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "unsuppress", "suppress a" }, service.Calls);
	}

	[TestMethod]
	public void LeftoverToastsAreClearedOnlyOnce()
	{
		RecordingNotificationService service = new();
		ShownEventNotifications fresh = new(service, _preferences, _time);

		fresh.Show(Event("a"));
		fresh.Show(Event("b"));
		_time.Advance(_wait);

		CollectionAssert.AreEqual(new[] { "unsuppress", "suppress b" }, service.Calls);
	}
}
