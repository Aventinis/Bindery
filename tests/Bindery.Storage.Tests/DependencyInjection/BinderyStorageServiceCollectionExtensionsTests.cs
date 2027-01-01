using Bindery.Core.Reading;
using Bindery.Core.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Storage.Tests.DependencyInjection;

public sealed class BinderyStorageServiceCollectionExtensionsTests
{
    private static readonly string _rootDirectory = Path.Combine(Path.GetTempPath(), "bindery-tests", "di");

    [Fact]
    public void AddBinderyStorage_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyStorage(_rootDirectory);

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyStorage_RegistersAllStorageServices()
    {
        var services = new ServiceCollection().AddBinderyStorage(_rootDirectory);
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider.GetService<IBookRepository>());
        Assert.NotNull(provider.GetService<ICaptureRepository>());
        Assert.NotNull(provider.GetService<ICaptureSplitRepository>());
        Assert.NotNull(provider.GetService<IPageRepository>());
        Assert.NotNull(provider.GetService<IPageTextRepository>());
        Assert.NotNull(provider.GetService<IPageLayoutRepository>());
        Assert.NotNull(provider.GetService<IPageProcessingRepository>());
        Assert.NotNull(provider.GetService<IPagePictureRepository>());
        Assert.NotNull(provider.GetService<IChapterRepository>());
        Assert.NotNull(provider.GetService<IReadingPositionRepository>());
        Assert.NotNull(provider.GetService<IReaderSettingsRepository>());
        Assert.NotNull(provider.GetService<IBookFileStore>());
    }

    [Fact]
    public void AddBinderyStorage_DoesNotTouchTheDiskUntilFirstUse()
    {
        var rootDirectory = Path.Combine(Path.GetTempPath(), "bindery-tests", Guid.NewGuid().ToString("N"));

        using var provider = new ServiceCollection().AddBinderyStorage(rootDirectory).BuildServiceProvider();
        _ = provider.GetRequiredService<IBookRepository>();

        Assert.False(Directory.Exists(rootDirectory));
    }

    [Fact]
    public void AddBinderyStorage_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyStorage(_rootDirectory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddBinderyStorage_ThrowsForBlankRootDirectory(string rootDirectory)
    {
        var services = new ServiceCollection();

        Assert.Throws<ArgumentException>(() => services.AddBinderyStorage(rootDirectory));
    }
}
