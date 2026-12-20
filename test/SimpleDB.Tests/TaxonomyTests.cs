namespace SimpleDB.Tests;

public class TaxonomyTests
{
    private const string ArdeidaeId = "MSTSNM:Arter:495067e4-f785-ea11-aa77-501ac539d1ea";

    [Fact]
    public void GetById_ReturnsTheRightTaxon()
    {
        // Arrange
        var taxonomy = Taxonomy.Load();

        // Act
        var taxon = taxonomy.GetById(ArdeidaeId);

        // Assert
        Assert.NotNull(taxon);
        Assert.Equal("Ardeidae", taxon.ScientificName);
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        // Arrange
        var taxonomy = Taxonomy.Load();

        // Act
        var taxon = taxonomy.GetById("not-a-taxon");

        // Assert
        Assert.Null(taxon);
    }

    [Fact]
    public void FindByDanishName_Fiskehejre_GivesArdeaCinerea()
    {
        // Arrange
        var taxonomy = Taxonomy.Load();

        // Act
        var taxon = taxonomy.GetByVernacularName("Fiskehejre");

        // Assert
        Assert.NotNull(taxon);
        Assert.Equal("Ardea cinerea", taxon.ScientificName);
    }

    [Fact]
    public void GetSuperTaxon_OfArdeidae_IsPelecaniformes()
    {
        // Arrange
        var taxonomy = Taxonomy.Load();
        var ardeidae = taxonomy.GetById(ArdeidaeId)!;

        // Act
        var superTaxon = taxonomy.getSuperTaxon(ardeidae);

        // Assert
        Assert.NotNull(superTaxon);
        Assert.Equal("Pelecaniformes", superTaxon.ScientificName);
    }

    [Fact]
    public void GetSubtaxons_OfArdeidae_ContainsArdea()
    {
        // Arrange
        var taxonomy = Taxonomy.Load();
        var ardeidae = taxonomy.GetById(ArdeidaeId)!;

        // Act
        var subtaxons = taxonomy.GetSubtaxons(ardeidae);

        // Assert
        Assert.Contains(subtaxons, t => t.ScientificName == "Ardea");
    }
}