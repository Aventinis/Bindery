using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Storage.Tests.DependencyInjection;

public sealed class BinderyStorageServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyStorage_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyStorage();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyStorage_ProducesValidServiceProvider()
    {
        var services = new ServiceCollection().AddBinderyStorage();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider);
    }

    [Fact]
    public void AddBinderyStorage_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyStorage());
    }
}
