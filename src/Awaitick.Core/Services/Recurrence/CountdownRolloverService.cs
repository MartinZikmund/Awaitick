using Awaitick.Core.Messages;
using Awaitick.Core.Models;
using Awaitick.Core.Services.Data;
using Awaitick.Core.Services.EventCountdownManager;
using CommunityToolkit.Mvvm.Messaging;

namespace Awaitick.Core.Services.Recurrence;

public sealed class CountdownRolloverService : ICountdownRolloverService
{
	private readonly IDataService _dataService;
	private readonly ICountdownsDataService _countdownsDataService;
	private readonly RecurrenceCalculator _calculator;
	private readonly IMessenger _messenger;
	private readonly TimeProvider _timeProvider;
	private readonly ILogger<CountdownRolloverService> _logger;

	public CountdownRolloverService(
		IDataService dataService,
		ICountdownsDataService countdownsDataService,
		RecurrenceCalculator calculator,
		IMessenger messenger,
		TimeProvider timeProvider,
		ILogger<CountdownRolloverService> logger)
	{
		_dataService = dataService ?? throw new ArgumentNullException(nameof(dataService));
		_countdownsDataService = countdownsDataService ?? throw new ArgumentNullException(nameof(countdownsDataService));
		_calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
		_messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
		_timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));
	}

	public async Task<int> RollOverAllAsync()
	{
		var moved = 0;
		foreach (var countdown in await _dataService.GetCountdownsAsync())
		{
			try
			{
				if (await RollOverAsync(countdown))
				{
					moved++;
				}
			}
			catch (Exception ex)
			{
				// One broken event must not keep the others stuck in the past.
				_logger.LogError(ex, "Failed to roll over countdown {CountdownId}.", countdown.Id);
			}
		}

		return moved;
	}

	public async Task<bool> RollOverAsync(string countdownId)
	{
		var countdown = await _dataService.GetCountdownAsync(countdownId);
		return countdown is not null && await RollOverAsync(countdown);
	}

	public DateTimeOffset? GetRolloverTime(EventCountdown countdown)
	{
		ArgumentNullException.ThrowIfNull(countdown);

		return countdown is { Recurrence: { } rule, SeriesStart: { } seriesStart }
			? _calculator.GetCelebrationEnd(rule, seriesStart, countdown.CelebrationMinutes, countdown.TargetDateTime)
			: null;
	}

	private async Task<bool> RollOverAsync(EventCountdown countdown)
	{
		if (countdown is not { Recurrence: { } rule, SeriesStart: { } seriesStart })
		{
			return false;
		}

		var current = _calculator.ResolveCurrent(rule, seriesStart, countdown.CelebrationMinutes, _timeProvider.GetLocalNow());
		if (current == countdown.TargetDateTime)
		{
			return false;
		}

		countdown.TargetDateTime = current;

		// Saving through this service also refreshes the event's tiles and notifications.
		await _countdownsDataService.UpdateCountdownAsync(countdown);
		_messenger.Send(new CountdownUpdatedMessage(countdown.Id));
		return true;
	}
}
