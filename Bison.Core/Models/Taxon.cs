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