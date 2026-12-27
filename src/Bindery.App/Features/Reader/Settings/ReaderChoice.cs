using Bindery.Core.Reading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bindery.App.Features.Reader.Settings;

/// <summary>
/// One button of a settings row (e.g. "Sepia"): selected while the settings hold its value, tapping it chooses it.
/// </summary>
public sealed partial class ReaderChoice : ObservableObject
{
    private readonly Func<ReaderSettings, bool> _isChosenIn;

    /// <param name="label">Text of the button.</param>
    /// <param name="isChosenIn">Whether settings hold the value of this button.</param>
    /// <param name="choose">Chooses the value.</param>
    public ReaderChoice(string label, Func<ReaderSettings, bool> isChosenIn, Action choose)
    {
        Label = label;
        _isChosenIn = isChosenIn;
        ChooseCommand = new RelayCommand(choose);
    }

    public string Label { get; }

    public IRelayCommand ChooseCommand { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; private set; }

    /// <summary>Marks the button selected if the settings hold its value.</summary>
    public void Refresh(ReaderSettings settings)
    {
        IsSelected = _isChosenIn(settings);
    }
}
