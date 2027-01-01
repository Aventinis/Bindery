using Bindery.Core.Export;
using Bindery.Core.Reading;
using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Epub.Tests.DependencyInjection;

public sealed class BinderyEpubServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyEpub_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyEpub();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyEpub_ProducesValidServiceProvider()
    {
        var services = new ServiceCollection().AddBinderyEpub();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider.GetService<IEpubWriter>());
        Assert.NotNull(provider.GetService<IEpubReader>());
    }

    [Fact]
    public void AddBinderyEpub_RegistersTheWriterRulesOnceEvenWhenCalledTwice()
    {
        using var provider = new ServiceCollection().AddBinderyEpub().AddBinderyEpub().BuildServiceProvider();

        var rules = Assert.Single(provider.GetServices<IEbookRulesVersion>());
        Assert.Equal("epub", rules.Name);
        Assert.True(rules.Version >= 1);
    }

    [Fact]
    public void AddBinderyEpub_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyEpub());
    }
}
