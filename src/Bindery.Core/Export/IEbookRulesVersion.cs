namespace Bindery.Core.Export;

/// <summary>
/// The version of one library's rules that shape what an e-book holds (book text, chapters, the EPUB itself). Each
/// such library registers one; an e-book made with other versions than the app's can be made better (see
/// <see cref="EbookState.Improvable"/>).
/// </summary>
public interface IEbookRulesVersion
{
    /// <summary>A short, fixed name of the rules, unique among all registered rules (e.g. <c>text</c>).</summary>
    string Name { get; }

    /// <summary>Raised by the library whenever its rules change what an e-book holds or how it looks.</summary>
    int Version { get; }
}
