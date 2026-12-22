using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Core.Tests.DependencyInjection;

public sealed class BinderyCoreServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyCore_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyCore();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyCore_ProducesValidServiceProvider()
    {
        var services = new ServiceCollection().AddBinderyCore();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider);
    }

    [Fact]
    public void AddBinderyCore_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyCore());
    }
}
