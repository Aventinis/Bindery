using Bindery.Core.Models;

namespace Bindery.Core.Tests.Models;

public sealed class PageRoleExtensionsTests
{
    [Theory]
    [InlineData(PageRole.Text, true)]
    [InlineData(PageRole.Illustration, false)]
    [InlineData(PageRole.Contents, false)]
    [InlineData(PageRole.Skip, false)]
    public void IsBookText_OnlyHoldsForText(PageRole role, bool expected)
    {
        Assert.Equal(expected, role.IsBookText());
    }
}
