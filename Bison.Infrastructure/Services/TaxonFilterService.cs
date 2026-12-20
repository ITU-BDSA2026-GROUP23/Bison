using Models;
using Bison.Core.Interfaces;

public class TaxonFilterService : ITaxonFilterService
{
    // Returns the observations of the given taxon and all its subtaxons, using the verified Dafny filter.
    // Observations without a taxon are skipped first, because the Dafny code expects every observation to have one.
    public List<Observation> FilterByTaxon(Taxon root,List<Observation> observations){
        var withTaxon = observations.Where(o => o.Taxon != null).ToArray();
        var dafnyObservations = Dafny.Sequence<Observation>.FromElements(withTaxon);

        var result = FilterWrapper.__default.FilterObservations(root,dafnyObservations);

        return result.ToList();
    }
}