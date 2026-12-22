using System.Globalization;
using Awaitick.Core.DefaultData;
using Awaitick.Core.Models;
using Awaitick.Core.Services;
using Awaitick.Core.Services.EventCountdownManager;
using Awaitick.Core.Services.Recurrence;
using Awaitick.Core.Services.ScheduledNotification;
using Awaitick.Core.ViewModels;
using Awaitick.Services.Store;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MZikmund.Services.Dialogs;
using MZikmund.Toolkit.WinUI.Infrastructure;

namespace Awaitick.Core.Tests.Helpers;

/// <summary>
/// The editor with everything around it faked; time is Prague, 15 December 2026, 14:37.
/// </summary>
internal sealed class EditorHarness
{
	public static readonly DateTimeOffset Now = new(2026, 12, 15, 14, 37, 22, TimeSpan.FromHours(1));

	public EditorHarness(bool hasPro = true, params EventCountdown[] countdowns) : this(Now, hasPro, countdowns)
	{
	}

	public EditorHarness(DateTimeOffset now, bool hasPro = true, params EventCountdown[] countdowns) : this(now, hasPro, new NoDefaultBackgrounds(), countdowns)
	{
	}

	public EditorHarness(IDefaultBackgrounds backgrounds) : this(Now, true, backgrounds)
	{
	}

	public EditorHarness(DateTimeOffset now, TimeZoneInfo timeZone) : this(now, true, new NoDefaultBackgrounds(), timeZone)
	{
	}

	private EditorHarness(DateTimeOffset now, bool hasPro, IDefaultBackgrounds backgrounds, params EventCountdown[] countdowns) : this(now, hasPro, backgrounds, TestTime.Prague, countdowns)
	{
	}

	private EditorHarness(DateTimeOffset now, bool hasPro, IDefaultBackgrounds backgrounds, TimeZoneInfo timeZone, params EventCountdown[] countdowns)
	{
		Store = new SwitchableStoreService { HasPro = hasPro };
		Data = new InMemoryDataService(countdowns);
		Saving = new SavingCountdownsDataService(Data);
		ReswStringLocalizer localizer = new("en-US");
		RecurrenceSummaryFormatter formatter = new(localizer, CultureInfo.GetCultureInfo("en-US"));
		ManualTimeProvider time = new(now, timeZone);
		Time = time;
		ViewModel = new CountdownEditorViewModel(
			Saving,
			new NoImagePicker(),
			Data,
			new UnusedDialogService(),
			Store,
			localizer,
			Navigation,
			backgrounds,
			new NoXamlRoot(),
			new GrantingPermissionService(),
			new FakeAppPreferences(),
			new RecordingNotificationService(),
			new WeakReferenceMessenger(),
			new RecurrenceEditorViewModel(new RecurrenceCalculator(timeZone), formatter, localizer, time),
			formatter,
			time)
		{
			View = View,
		};
	}

	public CountdownEditorViewModel ViewModel { get; }

	/// <summary>
	/// Stands still until a test moves it on.
	/// </summary>
	public ManualTimeProvider Time { get; }

	public InMemoryDataService Data { get; }

	public SavingCountdownsDataService Saving { get; }

	public RecordingNavigationService Navigation { get; } = new();

	public AnsweringEditorView View { get; } = new();

	public SwitchableStoreService Store { get; }

	public Task EditAsync(string id) => ViewModel.LoadAsync(CountdownEditorViewModel.NavigationModel.CreateEdit(id));

	public Task AddAsync() => ViewModel.LoadAsync(CountdownEditorViewModel.NavigationModel.CreateAdd());
}

internal sealed class AnsweringEditorView : ICountdownEditorViewService
{
	public int Asked { get; private set; }

	public bool Discards { get; set; }

	public Task<bool> ConfirmDiscardAsync()
	{
		Asked++;
		return Task.FromResult(Discards);
	}
}

internal sealed class SwitchableStoreService : IStoreService
{
	public bool HasPro { get; set; }

	/// <summary>
	/// Asking for Pro fails, as when the Store cannot be reached.
	/// </summary>
	public bool Throws { get; set; }

	public Task<string?> GetPriceAsync() => Task.FromResult<string?>(null);

	/// <summary>
	/// While set, asking for Pro waits until the test completes it.
	/// </summary>
	public TaskCompletionSource? Gate { get; set; }

	public async Task<bool> HasProAsync()
	{
		if (Gate is { } gate)
		{
			await gate.Task;
		}

		return Throws ? throw new InvalidOperationException("The Store is away.") : HasPro;
	}

	public Task<bool> TryPurchaseProAsync() => Task.FromResult(HasPro = true);
}

internal sealed class SavingCountdownsDataService(InMemoryDataService data) : ICountdownsDataService
{
	public List<EventCountdown> Saved { get; } = new();

	/// <summary>
	/// While set, saving waits until the test completes it.
	/// </summary>
	public TaskCompletionSource? Gate { get; set; }

	public Task AddCountdownsAsync(params EventCountdown[] eventCountdowns) => throw new NotSupportedException();

	public async Task AddCountdownAsync(EventCountdown eventCountdown)
	{
		// The real one hands out the id of a new event.
		eventCountdown.Id ??= Guid.NewGuid().ToString();
		Saved.Add(eventCountdown);
		await data.AddCountdownAsync(eventCountdown);
	}

	public async Task UpdateCountdownAsync(EventCountdown eventCountdown)
	{
		if (Gate is { } gate)
		{
			await gate.Task;
		}

		Saved.Add(eventCountdown);
		await data.UpdateCountdownAsync(eventCountdown);
	}

	public Task DeleteCountdownAsync(EventCountdown eventCountdown) => throw new NotSupportedException();
}

internal sealed class NoImagePicker : IImagePickerService
{
	public Task<Uri?> PickAsync() => Task.FromResult<Uri?>(null);
}

internal sealed class NoDefaultBackgrounds : IDefaultBackgrounds
{
	public Task<DefaultBackground[]> GetDefaultBackgroundsAsync() => Task.FromResult(Array.Empty<DefaultBackground>());
}

internal sealed class ThreeDefaultBackgrounds : IDefaultBackgrounds
{
	public Task<DefaultBackground[]> GetDefaultBackgroundsAsync() => Task.FromResult(new[] { new DefaultBackground("Beach"), new DefaultBackground("Snow"), new DefaultBackground("Forest") });
}

internal sealed class NoXamlRoot : IXamlRootProvider
{
	public XamlRoot XamlRoot => null!;
}

internal sealed class GrantingPermissionService : INotificationPermissionService
{
	public Task<bool> RequestPermissionWithDialogsAsync() => Task.FromResult(true);

	public Task<bool> RequestPermissionAsync() => Task.FromResult(true);
}

internal sealed class UnusedDialogService : IDialogService
{
	public Task<ContentDialogResult> ShowAsync(string title, string content) => throw new NotSupportedException();

	public Task<ContentDialogResult> ShowAsync(ContentDialog contentDialog) => throw new NotSupportedException();
}
