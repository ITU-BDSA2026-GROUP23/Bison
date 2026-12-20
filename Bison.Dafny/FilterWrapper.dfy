include "Filter.dfy"

module FilterWrapper {
    import opened Models
    import opened BisonFilter

    // The function our C# code calls (FilterWrapper.__default.FilterObservations in TaxonFilterService).
    // It just calls FilterBy. It is in its own module because week 7 asks for a wrapped version in a second module.
    function FilterObservations(root: Taxon, observations: seq<Observation>): seq<Observation>
        ensures FilterObservations(root, observations) == FilterBy(root, observations)
    {
        FilterBy(root, observations)
    }
}