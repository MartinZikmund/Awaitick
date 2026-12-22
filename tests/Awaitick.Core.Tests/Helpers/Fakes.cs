using Awaitick.Core.Models;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.EventCountdownManager;

namespace Awaitick.Core.Tests.Helpers;

internal sealed class FixedTimeProvider(DateTimeOffset now, TimeZoneInfo timeZone) : TimeProvider
{
	public DateTimeOffset Now { get; set; } = now;

	public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();

	public override TimeZoneInfo LocalTimeZone => timeZone;
}

/// <summary>
/// Hands out copies, like the real database does.
/// </summary>
internal sealed class InMemoryDataService : IDataService
{
	private readonly Dictionary<string, EventCountdown> _countdowns = new();

	public InMemoryDataService(params EventCountdown[] countdowns)
	{
		foreach (var countdown in countdowns)
		{
			_countdowns[countdown.Id] = Copy(countdown);
		}
	}

	public Task InitializeAsync() => Task.CompletedTask;

	public Task<List<EventCountdown>> GetCountdownsAsync() =>
		Task.FromResult(_countdowns.Values.OrderBy(c => c.TargetDateTime).Select(Copy).ToList());

	public Task<EventCountdown?> GetCountdownAsync(string id) =>
		Task.FromResult(_countdowns.TryGetValue(id, out var countdown) ? Copy(countdown) : null);

	public Task UpdateCountdownAsync(EventCountdown eventCountdown)
	{
		_countdowns[eventCountdown.Id] = Copy(eventCountdown);
		return Task.CompletedTask;
	}

	public async Task UpdateCountdownsAsync(params EventCountdown[] eventCountdowns)
	{
		foreach (var countdown in eventCountdowns)
		{
			await UpdateCountdownAsync(countdown);
		}
	}

	public Task UpdateMyOrderAsync(IReadOnlyList<string> idsInOrder)
	{
		for (var position = 0; position < idsInOrder.Count; position++)
		{
			if (_countdowns.TryGetValue(idsInOrder[position], out var countdown))
			{
				countdown.MyOrder = position;
			}
		}

		return Task.CompletedTask;
	}

	public Task DeleteCountdownAsync(string id)
	{
		_countdowns.Remove(id);
		return Task.CompletedTask;
	}

	public Task AddCountdownAsync(EventCountdown eventCountdown) => UpdateCountdownAsync(eventCountdown);

	public Task AddCountdownsAsync(params EventCountdown[] sampleEvents) => UpdateCountdownsAsync(sampleEvents);

	public Task DeleteAllCountdownsAsync()
	{
		_countdowns.Clear();
		return Task.CompletedTask;
	}

	private static EventCountdown Copy(EventCountdown source) => new()
	{
		Id = source.Id,
		Name = source.Name,
		CelebrationMessage = source.CelebrationMessage,
		TargetDateTime = source.TargetDateTime,
		BackgroundImageUri = source.BackgroundImageUri,
		BackgroundImageOpacity = source.BackgroundImageOpacity,
		BackgroundImageVerticalPosition = source.BackgroundImageVerticalPosition,
		BackgroundColor = source.BackgroundColor,
		TextTheme = source.TextTheme,
		Recurrence = source.Recurrence,
		SeriesStart = source.SeriesStart,
		CelebrationMinutes = source.CelebrationMinutes,
		LayoutKey = source.LayoutKey,
		FontKey = source.FontKey,
		MovementKey = source.MovementKey,
		EffectKey = source.EffectKey,
		MyOrder = source.MyOrder,
	};
}

/// <summary>
/// Stands in for the service that saves and reschedules notifications and tiles.
/// </summary>
internal sealed class RecordingCountdownsDataService(IDataService dataService) : ICountdownsDataService
{
	public List<EventCountdown> Updated { get; } = new();

	public string? FailForId { get; set; }

	public Task UpdateCountdownAsync(EventCountdown eventCountdown)
	{
		if (eventCountdown.Id == FailForId)
		{
			throw new InvalidOperationException("Disk on fire.");
		}

		Updated.Add(eventCountdown);
		return dataService.UpdateCountdownAsync(eventCountdown);
	}

	public Task AddCountdownsAsync(params EventCountdown[] eventCountdowns) => throw new NotSupportedException();

	public Task AddCountdownAsync(EventCountdown eventCountdown) => throw new NotSupportedException();

	public Task DeleteCountdownAsync(EventCountdown eventCountdown) => throw new NotSupportedException();
}
