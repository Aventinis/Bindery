using Bindery.Core.Imaging;
using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Imaging.Tests.DependencyInjection;

public sealed class BinderyImagingServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyImaging_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyImaging();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyImaging_ProducesValidServiceProvider()
    {
        var services = new ServiceCollection().AddBinderyImaging();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider);
    }

    [Fact]
    public void AddBinderyImaging_RegistersThumbnailRenderer()
    {
        using var provider = new ServiceCollection().AddBinderyImaging().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IThumbnailRenderer>());
    }

    [Fact]
    public void AddBinderyImaging_RegistersGutterDetector()
    {
        using var provider = new ServiceCollection().AddBinderyImaging().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IGutterDetector>());
    }

    [Fact]
    public void AddBinderyImaging_RegistersPagePreparer()
    {
        using var provider = new ServiceCollection().AddBinderyImaging().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IPagePreparer>());
    }

    [Fact]
    public void AddBinderyImaging_RegistersSharpnessMeter()
    {
        using var provider = new ServiceCollection().AddBinderyImaging().BuildServiceProvider();

        Assert.NotNull(provider.GetService<ISharpnessMeter>());
    }

    [Fact]
    public void AddBinderyImaging_RegistersPictureRegionFinder()
    {
        using var provider = new ServiceCollection().AddBinderyImaging().BuildServiceProvider();

        Assert.True(provider.GetService<IPictureRegionFinder>()?.Version >= 1);
    }

    [Fact]
    public void AddBinderyImaging_RegistersSpreadPictureRenderer()
    {
        using var provider = new ServiceCollection().AddBinderyImaging().BuildServiceProvider();

        Assert.NotNull(provider.GetService<ISpreadPictureRenderer>());
    }

    [Fact]
    public void AddBinderyImaging_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyImaging());
    }
}
