using Optiwin.Core.Software;
using Xunit;

namespace Optiwin.Core.Tests;

public class SoftwareCatalogTests
{
    [Fact]
    public void Catalog_HasUniqueIdsAndPopulatesAllCategories()
    {
        var all = SoftwareCatalog.GetAll();
        Assert.True(all.Count >= 40);

        var ids = all.Select(a => a.WingetId).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var cat in Enum.GetValues<SoftwareCategory>())
        {
            Assert.Contains(all, a => a.Category == cat);
        }

        foreach (var app in all)
        {
            Assert.False(string.IsNullOrWhiteSpace(app.WingetId));
            Assert.False(string.IsNullOrWhiteSpace(app.Name));
            Assert.False(string.IsNullOrWhiteSpace(app.Description));
            Assert.Contains('.', app.WingetId);
        }
    }
}
