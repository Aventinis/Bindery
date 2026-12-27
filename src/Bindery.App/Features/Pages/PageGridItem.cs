using Bindery.App.Resources.Strings;
using Bindery.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bindery.App.Features.Pages;

/// <summary>
/// A capture in the page overview. The preview path and the split check are filled in later, after the
/// preview was created and the capture was split.
/// </summary>
public sealed partial class PageGridItem(ScanCapture capture, string? thumbnailPath) : ObservableObject
{
    public ScanCapture Capture { get; } = capture;

    [ObservableProperty]
    public partial string? ThumbnailPath { get; set; } = thumbnailPath;

    [ObservableProperty]
    public partial int Number { get; set; } = capture.Position + 1;

    /// <summary>Whether text recognition failed on a page of this capture.</summary>
    [ObservableProperty]
    public partial bool HasFailedPage { get; set; }

    /// <summary>The roles of the capture's pages if one of them is not text, e.g. "Contents | Text".</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRoleBadge))]
    public partial string? RoleBadge { get; set; }

    public bool HasRoleBadge => RoleBadge is not null;

    /// <summary>Whether a page of the book text on this capture has uncertain recognized text.</summary>
    [ObservableProperty]
    public partial bool NeedsTextReview { get; set; }

    /// <summary>Whether the user edited the text of a page of this capture; retaking it would lose that text.</summary>
    public bool HasEditedText { get; set; }

    /// <summary>Whether the detected split line is uncertain and should be checked.</summary>
    [ObservableProperty]
    public partial bool NeedsSplitCheck { get; set; }

    public bool IsDoublePage => Capture.Mode == CaptureMode.DoublePage;

    public string ModeText => Capture.Mode == CaptureMode.DoublePage
        ? AppResources.PagesModeDouble
        : AppResources.PagesModeSingle;
}
