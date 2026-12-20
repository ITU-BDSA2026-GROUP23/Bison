using Models;
using Bison.Core.Interfaces;

public class TaxonFilterService : ITaxonFilterService
{
    public List<Observation> FilterByTaxon(Taxon root,List<Observation> observations){
        var withTaxon = observations.Where(o => o.Taxon != null).ToArray();
        var dafnyObservations = Dafny.Sequence<Observation>.FromElements(withTaxon);

        var result = FilterWrapper.__default.FilterObservations(root,dafnyObservations);

        return result.ToList();
    }
}