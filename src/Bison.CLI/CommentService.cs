using SimpleDB;

public class CommentService
{
    private readonly CSVDatabase<ObserveCheep> dbObserve;
    private readonly CSVDatabase<CommentCheep> dbComment;

    // Gets both databases from outside, so the web service and the tests can choose which CSV files to use.
    public CommentService(CSVDatabase<ObserveCheep> dbObserve, CSVDatabase<CommentCheep> dbComment)
    {
        this.dbObserve = dbObserve;
        this.dbComment = dbComment;
    }

    // Saves a comment, but only if the observation it comments on exists, so no comment points to nothing.
    // Returns true if it worked, or false with an error message in "error". Used by the web service's /comment endpoint.
    public bool TryAddComment(string author, string text, int observationId, out string? error)
    {
        bool observationExists = dbObserve.Read().Any(o => o.id == observationId);
        if (!observationExists)
        {
            error = $"Observation {observationId} does not exist.";
            return false;
        }

        var comment = new CommentCheep(author, text, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), observationId);
        dbComment.Store(comment);
        error = null;
        return true;
    }
}