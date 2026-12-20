using SimpleDB;

public class ProposalService
{
    private readonly CSVDatabase<ProposalCheep> dbProposal;
    private readonly CSVDatabase<ObserveCheep> dbObserve;
    // Loaded once and shared, so the taxon CSV file is not read again for every proposal.
    private static readonly Taxonomy taxonomy = Taxonomy.Load();
    // Gets both databases from outside, so the web service and the tests can choose which CSV files to use.
    public ProposalService(CSVDatabase<ProposalCheep> dbProposal, CSVDatabase<ObserveCheep> dbObserve)
    {
        this.dbProposal = dbProposal;
        this.dbObserve = dbObserve;
    }

    // Saves a proposal, but only if both the observation and the taxon exist, so no proposal points to nothing.
    // Returns true if it worked, or false with an error message in "error". Used by the web service's /proposal endpoint.
    public bool TryAddProposal(string author, string taxonId, int observationId, out string? error)
    {
        bool observationExists = dbObserve.Read().Any(o => o.id == observationId);
        if (!observationExists)
        {
            error = $"Observation {observationId} does not exist.";
            return false;
        }

        bool taxonExists = taxonomy.GetById(taxonId) != null;
        if (!taxonExists)
        {
            error = $"Taxon {taxonId} does not exist.";
            return false;
        }
    
        var proposal = new ProposalCheep(author, taxonId, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), observationId);
        dbProposal.Store(proposal);
        error = null;
        return true;
    }
}