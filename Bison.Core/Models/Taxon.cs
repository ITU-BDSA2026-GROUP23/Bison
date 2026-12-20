using System.Collections.Generic;
namespace Models;

public class Taxon
{
    public int TaxonId { get; set; }
    public string dwc_TaxonID { get; set; } = "";
    public string? VernacularName { get; set; }
    public string? ScientificName { get; set; }
    public Taxon? Parent { get; set; }
    public List<Taxon> Children { get; set; } = new();

    // Returns true if this taxon is somewhere below the given taxon in the tree, by walking up through the parents.
    // It starts at the parent, so a taxon is not a subtaxon of itself.
    // The verified Dafny filter calls this method ({:extern}), which is why the name starts with a small letter.
    public bool isSubTaxon(Taxon ancestor)
    {
        Taxon? current = Parent;
        while (current != null)
        {
            if (current.TaxonId == ancestor.TaxonId)
            {
                return true;
            }
            current = current.Parent;
        }
        return false;
    }
}