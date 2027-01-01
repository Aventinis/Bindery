using Bindery.Core.Export;
using Bindery.Core.Text;
using Bindery.Text.Chapters;
using Bindery.Text.Contents;
using Bindery.Text.Derivation;
using Bindery.Text.PageRoles;
using Bindery.Text.PostProcessing;
using Bindery.Text.ReadingOrder;
using Bindery.Text.Rules;
using Bindery.Text.Typography;
using Bindery.Text.WordCheck;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the services of the <c>Bindery.Text</c> library.
/// </summary>
public static class BinderyTextServiceCollectionExtensions
{
    /// <summary>
    /// Adds all services of <c>Bindery.Text</c> to the service collection.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBinderyText(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IReadingOrder, ReadingOrderArranger>();
        services.AddSingleton<IPageRoleClassifier, PageRoleClassifier>();
        services.AddSingleton<IPageDerivation, PageDerivation>();
        services.AddSingleton<IPageLineExtractor, PageLineExtractor>();
        services.AddSingleton<IEditableTextFormatter, EditableTextFormatter>();

        // Page furniture rules run in this order.
        services.AddSingleton<IPageFurnitureRule, PageNumberRule>();
        services.AddSingleton<IPageFurnitureRule>(new RunningLineRule(PageEdge.Top));
        services.AddSingleton<IPageFurnitureRule>(new RunningLineRule(PageEdge.Bottom));
        services.AddSingleton<IBookTextComposer, BookTextComposer>();
        services.AddSingleton<IChapterSuggester, ChapterSuggester>();
        services.AddSingleton<IChapterDivider, ChapterDivider>();
        services.AddSingleton<IQuotationTypesetter, QuotationTypesetter>();
        services.AddSingleton<IContentsReader, ContentsReader>();
        services.AddSingleton<IContentsChapterMatcher, ContentsChapterMatcher>();
        services.AddSingleton<IPageWordExtractor, PageWordExtractor>();
        services.AddSingleton<IWordSuggester, WordSuggester>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IEbookRulesVersion, BookTextRules>());

        return services;
    }
}
