using Android.Gms.Extensions;
using Android.Graphics;
using Bindery.Core.Ocr;
using Xamarin.Google.MLKit.Vision.Common;
using Xamarin.Google.MLKit.Vision.Text;
using Xamarin.Google.MLKit.Vision.Text.Latin;
using MlKitText = Xamarin.Google.MLKit.Vision.Text.Text;

namespace Bindery.App.Ocr;

/// <summary>
/// Google ML Kit Text Recognition v2 with the bundled Latin model; needs neither network nor Play Services.
/// </summary>
internal sealed class MlKitOcrEngine : IOcrEngine, IDisposable
{
    private readonly ITextRecognizer _recognizer = TextRecognition.GetClient(TextRecognizerOptions.DefaultOptions);

    public string Name => "mlkit";

    public Task<OcrResult> RecognizeAsync(string imagePath, OcrOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(imagePath);
        ArgumentNullException.ThrowIfNull(options);

        // ML Kit ignores language hints for the Latin script; decoding runs off the UI thread.
        return Task.Run(() => RecognizeFileAsync(imagePath, cancellationToken), cancellationToken);
    }

    public void Dispose()
    {
        _recognizer.Close();
        _recognizer.Dispose();
    }

    private async Task<OcrResult> RecognizeFileAsync(string imagePath, CancellationToken cancellationToken)
    {
        using var bitmap = BitmapFactory.DecodeFile(imagePath)
            ?? throw new InvalidDataException($"The image '{imagePath}' could not be decoded.");

        try
        {
            using var image = InputImage.FromBitmap(bitmap, 0);
            var text = await _recognizer.Process(image).AsAsync<MlKitText>().WaitAsync(cancellationToken);

            return MlKitResultMapper.Map(text, bitmap.Width, bitmap.Height);
        }
        finally
        {
            bitmap.Recycle();
        }
    }
}
