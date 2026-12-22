using Microsoft.Extensions.DependencyInjection;

namespace Bindery.Pipeline.Tests.DependencyInjection;

public sealed class BinderyPipelineServiceCollectionExtensionsTests
{
    [Fact]
    public void AddBinderyPipeline_ReturnsSameCollectionForChaining()
    {
        var services = new ServiceCollection();

        var result = services.AddBinderyPipeline();

        Assert.Same(services, result);
    }

    [Fact]
    public void AddBinderyPipeline_ProducesValidServiceProvider()
    {
        var services = new ServiceCollection().AddBinderyPipeline();
        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };

        using var provider = services.BuildServiceProvider(options);

        Assert.NotNull(provider);
    }

    [Fact]
    public void AddBinderyPipeline_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyPipeline());
    }
}
