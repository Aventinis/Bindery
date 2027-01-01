using Bindery.App.Resources.Strings;

namespace Bindery.App.Features.Chapters;

public partial class ChaptersPage : ContentPage
{
    private readonly ChaptersViewModel _viewModel;

    public ChaptersPage(ChaptersViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // The view model handles its own errors; awaiting here only keeps the load in sequence.
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        _viewModel.LoadCommand.Cancel();
        base.OnDisappearing();
    }

    /// <summary>The back button leaves the paragraph choice before it leaves the screen.</summary>
    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.IsPicking)
        {
            _viewModel.CancelPickingCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private async void OnChapterSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ChapterListItem item)
        {
            return;
        }

        ChapterList.SelectedItem = null;

        var changeLevel = item.IsPart ? AppResources.ChaptersMakeChapter : AppResources.ChaptersMakePart;
        var action = await DisplayActionSheetAsync(
            item.Title,
            AppResources.DialogCancel,
            AppResources.ChaptersDelete,
            AppResources.ChaptersRename,
            changeLevel);

        if (action == changeLevel)
        {
            await _viewModel.ToggleLevelAsync(item);
        }
        else if (action == AppResources.ChaptersRename)
        {
            var title = await AskTitleAsync(item.Title, AppResources.DialogSave);

            if (title is not null)
            {
                await _viewModel.RenameAsync(item, title);
            }
        }
        else if (action == AppResources.ChaptersDelete)
        {
            await _viewModel.DeleteAsync(item);
        }
    }

    private async void OnParagraphSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not ParagraphItem item)
        {
            return;
        }

        ParagraphList.SelectedItem = null;

        var title = await AskTitleAsync(_viewModel.DefaultTitle(item), AppResources.ChaptersAddConfirm);

        if (title is not null)
        {
            await _viewModel.AddChapterAsync(item, title);
        }
    }

    /// <summary>Asks for a chapter title; <see langword="null"/> if the dialog was cancelled.</summary>
    private Task<string?> AskTitleAsync(string initialTitle, string accept)
    {
        return DisplayPromptAsync(
            AppResources.ChaptersTitlePrompt,
            string.Empty,
            accept,
            AppResources.DialogCancel,
            initialValue: initialTitle);
    }
}
