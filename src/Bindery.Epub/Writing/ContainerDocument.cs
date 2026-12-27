using System.Xml.Linq;

namespace Bindery.Epub.Writing;

/// <summary><c>META-INF/container.xml</c>: points the reader to the package document.</summary>
internal static class ContainerDocument
{
    private static readonly XNamespace _container = "urn:oasis:names:tc:opendocument:xmlns:container";

    public static XDocument Create()
    {
        var rootFile = new XElement(
            _container + "rootfile",
            new XAttribute("full-path", EpubPaths.ContentFolder + EpubPaths.Package),
            new XAttribute("media-type", "application/oebps-package+xml"));

        return new XDocument(
            new XElement(
                _container + "container",
                new XAttribute("version", "1.0"),
                new XElement(_container + "rootfiles", rootFile)));
    }
}
