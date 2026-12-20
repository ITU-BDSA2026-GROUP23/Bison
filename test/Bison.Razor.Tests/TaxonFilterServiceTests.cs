using Models;

namespace Bison.Razor.Tests;

public class TaxonFilterServiceTests
{
    private readonly Taxon pelecaniformes = new() { TaxonId = 1, VernacularName = "Årefodede" };
    private readonly Taxon ardeidae;
    private readonly Taxon ardea;
    private readonly Taxon fiskehejre;
    private readonly Taxon sulidae;

    private readonly TaxonFilterService service = new();

    public TaxonFilterServiceTests()
    {
        ardeidae = new Taxon { TaxonId = 2, VernacularName = "Hejrer", Parent = pelecaniformes };
        ardea = new Taxon { TaxonId = 8, Parent = ardeidae };
        fiskehejre = new Taxon { TaxonId = 26, VernacularName = "Fiskehejre", Parent = ardea };
        sulidae = new Taxon { TaxonId = 6, VernacularName = "Suler", Parent = pelecaniformes };
    }

    private static Observation Obs(string text, Taxon? taxon) =>
        new() { Text = text, Taxon = taxon, Author = new Author { Name = "Tester" } };

    [Fact]
    public void Filter_SameTaxon_IsKept()
    {
        // Arrange
        var heron = Obs("heron", fiskehejre);

        // Act
        var result = service.FilterByTaxon(fiskehejre, new List<Observation> { heron });

        // Assert
        Assert.Single(result);
        Assert.Same(heron, result[0]);
    }

    [Fact]
    public void Filter_EmptyList_IsEmpty()
    {
        // Act
        var result = service.FilterByTaxon(ardeidae, new List<Observation>());

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void Filter_NoTaxon_IsSkipped()
    {
        // Arrange
        var noTaxon = Obs("unknown bird", null);
        var heron = Obs("heron", fiskehejre);

        // Act
        var result = service.FilterByTaxon(ardeidae, new List<Observation> { noTaxon, heron });

        // Assert
        Assert.Single(result);
        Assert.Equal("heron", result[0].Text);
    }

    [Fact]
    public void Filter_Parent_KeepsSubTaxons()
    {
        // Arrange
        var parent = Obs("parent", ardeidae);
        var child = Obs("child", ardea);
        var grandchild = Obs("grandchild", fiskehejre);
        var unrelated = Obs("unrelated", sulidae);

        // Act
        var result = service.FilterByTaxon(ardeidae, new List<Observation> { parent, child, grandchild, unrelated });

        // Assert
        Assert.Equal(new[] { "parent", "child", "grandchild" }, result.Select(o => o.Text));
    }

    [Fact]
    public void Filter_Child_SkipsParent()
    {
        // Arrange
        var parent = Obs("parent", ardeidae);
        var child = Obs("child", ardea);
        var grandchild = Obs("grandchild", fiskehejre);
        var unrelated = Obs("unrelated", sulidae);

        // Act
        var result = service.FilterByTaxon(ardea, new List<Observation> { parent, child, grandchild, unrelated });

        // Assert
        Assert.Equal(new[] { "child", "grandchild" }, result.Select(o => o.Text));
    }
}
