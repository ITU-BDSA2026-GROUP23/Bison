using CsvHelper;
using System.Globalization;
using System.Reflection;

namespace SimpleDB;
public record Taxonomy
{
    private List <Taxon> taxons;

    // Creates the taxonomy from a list of taxons. Normally Load is used instead, which reads them from the CSV file.
    public Taxonomy(List<Taxon> taxons)
    {
        this.taxons = taxons;
    }

    // Finds a taxon by its Darwin Core id (dwc:taxonID), or null if it does not exist.
    public Taxon? GetById(string id)
    {
        return taxons.FirstOrDefault(t => t.TaxonID == id);
    }

    // Finds a taxon by its Danish name (like "Fiskehejre"), or null if no taxon has that name.
    public Taxon? GetByVernacularName(string name)
    {
        return taxons.FirstOrDefault(t => t.VernacularName == name);
    }

    // Returns the direct parent of a taxon (for example the family of a genus), or null for the top taxon.
    public Taxon? getSuperTaxon(Taxon taxon)
    {
        return GetById(taxon.ParentNameUsageID);
    }

    // Returns the direct children of a taxon, i.e. all taxons whose parent is this taxon.
    public IEnumerable<Taxon> GetSubtaxons(Taxon taxon)
    {
        return taxons.Where(t => t.ParentNameUsageID == taxon.TaxonID);
    }

    // Reads all taxons from joined.csv, which is built into the .dll as an embedded resource,
    // so the taxonomy is always available without needing the CSV file next to the program.
    public static Taxonomy Load()
    {
        var assembly = Assembly.GetExecutingAssembly();

        var stream = assembly.GetManifestResourceStream("SimpleDB.joined.csv");

        using var reader = new StreamReader(stream!);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        csv.Read();
        csv.ReadHeader();

        var taxons = new List<Taxon>();

        while (csv.Read())
        {
            var taxon = new Taxon(
                csv.GetField("dwc:taxonID")!,
                csv.GetField("dwc:parentNameUsageID")!,
                csv.GetField("dwc:acceptedNameUsageID")!,
                csv.GetField("dwc:taxonomicStatus")!,
                csv.GetField("dwc:taxonRank")!,
                csv.GetField("dwc:scientificName")!,
                csv.GetField("dwc:scientificNameAuthorship")!,
                csv.GetField("dcterms:language")!,
                csv.GetField("dwc:vernacularName")!,
                csv.GetField("clb:merged") == "true"
            );

            taxons.Add(taxon);
        }

        return new Taxonomy(taxons);
    }
}