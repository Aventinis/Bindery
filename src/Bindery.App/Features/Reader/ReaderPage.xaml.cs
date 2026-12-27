using Bindery.App.Features.Reader.Bridge;
using Bindery.App.Resources.Strings;
using Bindery.Core.Reading;
using Microsoft.Extensions.Logging;

namespace Bindery.App.Features.Reader;

/// <summary>
/// The reader: a web view showing the reader page, which loads the book's outline and files from this page
/// (<c>book/outline.json</c>, <c>book/entry/…</c>) and reports positions and taps back. Changed reading settings
/// go to the page at once.
/// </summary>
public partial class ReaderPage : ContentPage
{
    private const string OutlinePath = "/book/outline.json";
    private const string EntryPath = "/book/entry/";

    private readonly ReaderViewModel _viewModel;
    private readonly ILogger<ReaderPage> _logger;

    public ReaderPage(ReaderViewModel viewModel, ILogger<ReaderPage> logger)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _logger = logger;
        BindingContext = viewModel;
        viewModel.MenuRequested += OnMenuRequested;
        viewModel.Settings.Changed += OnSettingsChanged;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            // Starts opening the book while the web view loads the reader page; the settings colour the screen.
            _ = _viewModel.Settings.LoadAsync();
            await _viewModel.GetBookAsync();
        }
        catch (Exception exception)
        {
            // The view model shows the error.
            _logger.LogDebug(exception, "The reader could not open the book.");
        }
    }

    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.Settings.IsOpen)
        {
            _viewModel.Settings.CloseCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    protected override void OnDisappearing()
    {
        Shell.SetNavBarIsVisible(this, true);
        base.OnDisappearing();
    }

    private void OnWebResourceRequested(object? sender, WebViewWebResourceRequestedEventArgs e)
    {
        var path = e.Uri.AbsolutePath;

        if (path == OutlinePath)
        {
            e.Handled = true;
            e.SetResponse(200, "OK", "application/json", _viewModel.GetOutlineJsonAsync());
        }
        else if (path.StartsWith(EntryPath, StringComparison.Ordinal))
        {
            var entry = Uri.UnescapeDataString(path[EntryPath.Length..]);
            e.Handled = true;
            e.SetResponse(200, "OK", ContentTypeOf(entry), _viewModel.GetEntryAsync(entry));
        }
    }

    private void OnRawMessageReceived(object? sender, HybridWebViewRawMessageReceivedEventArgs e)
    {
        var message = e.Message;
        MainThread.BeginInvokeOnMainThread(() => _viewModel.OnMessage(message));
    }

    private void OnMenuRequested(object? sender, EventArgs e)
    {
        Shell.SetNavBarIsVisible(this, !Shell.GetNavBarIsVisible(this));
    }

    private async void OnContentsClicked(object? sender, EventArgs e)
    {
        try
        {
            var contents = await _viewModel.GetContentsAsync();

            if (contents.Count == 0)
            {
                await DisplayAlertAsync(AppResources.ReaderContents, AppResources.ReaderNoContents, AppResources.DialogOk);
                return;
            }

            var labels = contents.Select(entry => entry.Label).ToArray();
            var choice = await DisplayActionSheetAsync(AppResources.ReaderContents, AppResources.DialogCancel, null, labels);
            var index = Array.IndexOf(labels, choice);

            if (index >= 0)
            {
                await Book.EvaluateJavaScriptAsync(ReaderScripts.GoTo(contents[index].Paragraph));
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Jumping to a chapter failed.");
        }
    }

    private async void OnRecreateClicked(object? sender, EventArgs e)
    {
        await _viewModel.RecreateAsync();

        if (!_viewModel.HasError)
        {
            await Book.EvaluateJavaScriptAsync(ReaderScripts.Reload());
        }
    }

    private async void OnSettingsChanged(object? sender, ReaderSettings settings)
    {
        try
        {
            await Book.EvaluateJavaScriptAsync(ReaderScripts.ApplySettings(settings));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Showing the reader settings failed.");
        }
    }

    private static string ContentTypeOf(string entry)
    {
        return Path.GetExtension(entry).ToLowerInvariant() switch
        {
            ".xhtml" => "application/xhtml+xml",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".css" => "text/css",
            _ => "application/octet-stream",
        };
    }
}
