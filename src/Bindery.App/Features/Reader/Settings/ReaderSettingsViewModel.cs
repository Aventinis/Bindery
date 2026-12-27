using System.Globalization;
using Bindery.App.Resources.Strings;
using Bindery.Core.Reading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Reader.Settings;

/// <summary>
/// The reader's settings panel: loads the stored settings once, changes them on a tap, tells the screen at once
/// (<see cref="Changed"/>) and stores them in the background, one save after the other so the last one wins.
/// </summary>
public sealed partial class ReaderSettingsViewModel : ObservableObject
{
    private readonly IReaderSettingsRepository _repository;
    private readonly ILogger<ReaderSettingsViewModel> _logger;
    private readonly Lock _lock = new();
    private Task<ReaderSettings>? _loading;
    private Task _saving = Task.CompletedTask;

    public ReaderSettingsViewModel(IReaderSettingsRepository repository, ILogger<ReaderSettingsViewModel> logger)
    {
        _repository = repository;
        _logger = logger;

        Fonts =
        [
            Choice(AppResources.ReaderFontSerif, ReaderFont.Serif),
            Choice(AppResources.ReaderFontSans, ReaderFont.Sans),
        ];
        LineSpacings =
        [
            Choice(AppResources.ReaderSpacingCompact, ReaderLineSpacing.Compact),
            Choice(AppResources.ReaderSpacingNormal, ReaderLineSpacing.Normal),
            Choice(AppResources.ReaderSpacingRelaxed, ReaderLineSpacing.Relaxed),
        ];
        Margins =
        [
            Choice(AppResources.ReaderMarginsNarrow, ReaderMargins.Narrow),
            Choice(AppResources.ReaderMarginsNormal, ReaderMargins.Normal),
            Choice(AppResources.ReaderMarginsWide, ReaderMargins.Wide),
        ];
        Themes =
        [
            Choice(AppResources.ReaderThemeDay, ReaderTheme.Day),
            Choice(AppResources.ReaderThemeSepia, ReaderTheme.Sepia),
            Choice(AppResources.ReaderThemeNight, ReaderTheme.Night),
        ];

        Show(ReaderSettings.Default);
    }

    /// <summary>Raised on the UI thread with the new settings whenever the reader changed one.</summary>
    public event EventHandler<ReaderSettings>? Changed;

    public IReadOnlyList<ReaderChoice> Fonts { get; }

    public IReadOnlyList<ReaderChoice> LineSpacings { get; }

    public IReadOnlyList<ReaderChoice> Margins { get; }

    public IReadOnlyList<ReaderChoice> Themes { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FontSizeText))]
    [NotifyCanExecuteChangedFor(nameof(SmallerCommand), nameof(LargerCommand))]
    public partial ReaderSettings Current { get; private set; } = ReaderSettings.Default;

    /// <summary>Colours of the current theme for the screen around the reader page.</summary>
    [ObservableProperty]
    public partial ReaderPalette Palette { get; private set; } = ReaderPalette.Of(ReaderSettings.Default.Theme);

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    public string FontSizeText => Current.FontSize.ToString(CultureInfo.CurrentCulture);

    /// <summary>The stored settings; loads them on the first call.</summary>
    public Task<ReaderSettings> LoadAsync()
    {
        lock (_lock)
        {
            return _loading ??= LoadStoredAsync();
        }
    }

    [RelayCommand]
    private void Open()
    {
        IsOpen = true;
    }

    [RelayCommand]
    private void Close()
    {
        IsOpen = false;
    }

    [RelayCommand(CanExecute = nameof(CanShrink))]
    private void Smaller()
    {
        Change(Current.Smaller());
    }

    private bool CanShrink() => Current.CanShrink;

    [RelayCommand(CanExecute = nameof(CanGrow))]
    private void Larger()
    {
        Change(Current.Larger());
    }

    private bool CanGrow() => Current.CanGrow;

    private ReaderChoice Choice(string label, ReaderFont font)
    {
        return new ReaderChoice(label, settings => settings.Font == font, () => Change(Current with { Font = font }));
    }

    private ReaderChoice Choice(string label, ReaderLineSpacing spacing)
    {
        return new ReaderChoice(label, settings => settings.LineSpacing == spacing, () => Change(Current with { LineSpacing = spacing }));
    }

    private ReaderChoice Choice(string label, ReaderMargins margins)
    {
        return new ReaderChoice(label, settings => settings.Margins == margins, () => Change(Current with { Margins = margins }));
    }

    private ReaderChoice Choice(string label, ReaderTheme theme)
    {
        return new ReaderChoice(label, settings => settings.Theme == theme, () => Change(Current with { Theme = theme }));
    }

    private async Task<ReaderSettings> LoadStoredAsync()
    {
        ReaderSettings settings;

        try
        {
            settings = await Task.Run(() => _repository.GetAsync());
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Loading the reader settings failed; the defaults apply.");
            settings = ReaderSettings.Default;
        }

        MainThread.BeginInvokeOnMainThread(() => Show(settings));

        return settings;
    }

    private void Change(ReaderSettings settings)
    {
        if (settings == Current)
        {
            return;
        }

        Show(settings);
        Changed?.Invoke(this, settings);
        _saving = SaveAfterAsync(_saving, settings);
    }

    private void Show(ReaderSettings settings)
    {
        Current = settings;
        Palette = ReaderPalette.Of(settings.Theme);

        foreach (var choice in Fonts.Concat(LineSpacings).Concat(Margins).Concat(Themes))
        {
            choice.Refresh(settings);
        }
    }

    private async Task SaveAfterAsync(Task previous, ReaderSettings settings)
    {
        await previous;

        try
        {
            await Task.Run(() => _repository.SetAsync(settings));
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Saving the reader settings failed.");
        }
    }
}
