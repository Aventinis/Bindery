using Bindery.Core.Preparation;
using Bindery.Core.Processing;

namespace Bindery.Pipeline.Processing;

/// <summary>
/// Cuts the page from its capture and prepares it for recognition (crop, deskew, grayscale) into the work file.
/// </summary>
internal sealed class PrepareImageStep(IPageImageService images) : IPageProcessingStep
{
    private const int FileBufferSize = 81920;

    public string Name => "prepare";

    public async Task ExecuteAsync(PageProcessingContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        await using (var output = new FileStream(
            context.WorkFilePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            FileBufferSize,
            FileOptions.Asynchronous))
        {
            await images.PrepareAsync(context.Page.Id, output, options: null, cancellationToken);
        }

        context.ImagePath = context.WorkFilePath;
    }
}
