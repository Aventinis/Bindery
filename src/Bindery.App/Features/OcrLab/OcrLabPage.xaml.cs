namespace Bindery.App.Features.OcrLab;

public partial class OcrLabPage : ContentPage
{
    public OcrLabPage(OcrLabViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
