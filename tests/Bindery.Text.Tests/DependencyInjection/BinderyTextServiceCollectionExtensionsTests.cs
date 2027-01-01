using Bindery.Core.Export;
using Bindery.Core.Text;
using Bindery.Text.PostProcessing;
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
    public void AddBinderyText_RegistersTheTextRulesOnceEvenWhenCalledTwice()
    {
        using var provider = new ServiceCollection().AddBinderyText().AddBinderyText().BuildServiceProvider();

        var rules = Assert.Single(provider.GetServices<IEbookRulesVersion>());
        Assert.Equal("text", rules.Name);
        Assert.True(rules.Version >= 1);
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
    public void AddBinderyText_RegistersThePageDerivation()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IPageDerivation>());
    }

    [Fact]
    public void AddBinderyText_RegistersTheCheckForMisreadWords()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IPageWordExtractor>());
        Assert.NotNull(provider.GetService<IWordSuggester>());
    }

    [Fact]
    public void AddBinderyText_RegistersTheTextPostProcessing()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IPageLineExtractor>());
        Assert.NotNull(provider.GetService<IEditableTextFormatter>());
        Assert.NotNull(provider.GetService<IBookTextComposer>());
    }

    [Fact]
    public void AddBinderyText_RegistersTheChapterServices()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        Assert.NotNull(provider.GetService<IChapterSuggester>());
        Assert.NotNull(provider.GetService<IChapterDivider>());
        Assert.NotNull(provider.GetService<IQuotationTypesetter>());
    }

    [Fact]
    public void AddBinderyText_RunsThePageNumberRuleBeforeTheRunningLines()
    {
        using var provider = new ServiceCollection().AddBinderyText().BuildServiceProvider();

        var rules = provider.GetServices<IPageFurnitureRule>().ToList();

        Assert.IsType<PageNumberRule>(rules[0]);
        Assert.Equal([PageEdge.Top, PageEdge.Bottom], rules.Skip(1).Cast<RunningLineRule>().Select(rule => rule.Edge));
    }

    [Fact]
    public void AddBinderyText_ThrowsForNullCollection()
    {
        IServiceCollection services = null!;

        Assert.Throws<ArgumentNullException>(() => services.AddBinderyText());
    }
}
