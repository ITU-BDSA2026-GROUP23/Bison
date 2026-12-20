module Models {
    class {:extern "Taxon"} Taxon {
        // Implemented in C# (Taxon.isSubTaxon): true if this taxon is somewhere below the given taxon.
        function {:extern} isSubTaxon(ancestor: Taxon): bool
    }

    class {:extern "Observation"} Observation {
        // Implemented in C# (Observation.getTaxon): the taxon of the observation.
        function {:extern} getTaxon(): Taxon
    }
}

module BisonFilter {

    import opened Models

    // The specification: the simplest possible description of the right result, used to check FilterBy against.
    // Keeps the observations of the root taxon or a subtaxon, in the same order. decreases |obs| proves it stops.
    function ExpectedFilter(root: Taxon, obs: seq<Observation>): seq<Observation>
    decreases |obs|
    {
    if |obs| == 0 then
        []
    else if obs[0].getTaxon() == root ||
            obs[0].getTaxon().isSubTaxon(root)
    then
        [obs[0]] + ExpectedFilter(root, obs[1..])
    else
        ExpectedFilter(root, obs[1..])
    }

    // The filter itself: returns the observations of the root taxon or one of its subtaxons.
    // Dafny proves the three ensures clauses: every returned observation matches, no matching observation
    // is left out, and the result is exactly the same as ExpectedFilter.
    function FilterBy(root: Taxon, obs: seq<Observation>): seq<Observation>
    ensures forall o :: (o in FilterBy(root, obs)) ==>
        (o.getTaxon() == root || o.getTaxon().isSubTaxon(root))

    ensures forall o ::
        ((o in obs) && (o.getTaxon() == root || o.getTaxon().isSubTaxon(root))) ==>
        (o in FilterBy(root, obs))

    ensures FilterBy(root, obs) == ExpectedFilter(root, obs)

    decreases |obs|
    {
    if |obs| == 0 then
        []
    else
        var current := obs[0];
        var remaining := FilterBy(root, obs[1..]);

        if current.getTaxon() == root ||
        current.getTaxon().isSubTaxon(root)
        then
        [current] + remaining
        else
        remaining
    }
}