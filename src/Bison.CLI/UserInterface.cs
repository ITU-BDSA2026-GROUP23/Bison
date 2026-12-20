using System.Globalization;
public class UserInterface

{
    // Turns a Unix timestamp into readable text like "09-15 14:09:20" (UTC).
    // InvariantCulture makes the output the same on every computer, so the tests give the same result everywhere.
    public static string FormatTimestamp(long unixSeconds) =>
    DateTimeOffset.FromUnixTimeSeconds(unixSeconds)
        .ToString("MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    // Prints each observation on its own line with author, text, time, id and location.
    // All printing is kept in this class, so Program.cs does not need to know how the output looks.
    public void PrintObservations(IEnumerable<ObserveCheep> cheeps)
    {
        foreach (var cheep in cheeps)
        {
            string formatted = FormatTimestamp(cheep.Timestamp);
            Console.WriteLine($"{cheep.Author} @ {cheep.Observation}: {formatted} (id: {cheep.id}, Location: {cheep.Location})");
        }
    }
    // Prints each comment on its own line, with the id of the observation it belongs to.
    public void PrintComments(IEnumerable<CommentCheep> cheeps)
    {
        foreach (var cheep in cheeps)
        {
            string formatted = FormatTimestamp(cheep.Timestamp);
            Console.WriteLine($"Comment by {cheep.Author} @ {cheep.Comment}: {formatted} (id: {cheep.id})");
        }
    }
    // Prints each proposal on its own line, with the proposed taxon id and the observation it belongs to.
    public void PrintProposals(IEnumerable<ProposalCheep> cheeps)
    {
        foreach (var cheep in cheeps)
        {
            string formatted = FormatTimestamp(cheep.Timestamp);
            Console.WriteLine($"Proposal by {cheep.Author} @ {cheep.TaxonId}: {formatted} (ObservationId: {cheep.ObservationId})");
        }
    }
}