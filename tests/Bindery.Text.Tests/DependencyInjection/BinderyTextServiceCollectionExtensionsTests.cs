using Bindery.Core.Text;
using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Text.Tests.DependencyInjection;

public sealed class BinderyTextServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyText_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyText();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyText_ProducesValidServiceProvider()
    {
        var services = new ServiceCollection().AddBinderyText();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider);
    }

    [Fact]
    public void AddBinderyText_RegistersTheReadingOrder()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IReadingOrder>());
    }

    [Fact]
    public void AddBinderyText_RegistersThePageRoleClassifier()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IPageRoleClassifier>());
    }

    [Fact]
    public void AddBinderyText_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyText());
    }
}
