using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bindery.App.Features.Pages;

/// <summary>
/// A capture in the page overview. The preview path is filled in later if it had to be created first.
/// </summary>
public sealed partial class PageGridItem(ScanCapture capture, string? thumbnailPath) : ObservableObject
{
    public ScanCapture Capture { get; } = capture;

    [ObservableProperty]
    public partial string? ThumbnailPath { get; set; } = thumbnailPath;

    [ObservableProperty]
    public partial int Number { get; set; } = capture.Position + 1;

    public string ModeText => Capture.Mode == CaptureMode.DoublePage
        ? AppResources.PagesModeDouble
        : AppResources.PagesModeSingle;
}
