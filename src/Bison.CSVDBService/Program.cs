using SimpleDB;

// The three CSV files are in the root of the repository. The paths only work when the service is started
// from its own folder (src/Bison.CSVDBService), for example with "dotnet run".
string CSVObservePath = "../../bison_observe_cli_db.csv";
string CSVCommentPath = "../../bison_comment_cli_db.csv";
string CSVProposalPath = "../../bison_proposal_cli_db.csv";

// One database object per CSV file (singleton pattern), shared by all the endpoints below.
CSVDatabase<ObserveCheep> dbObserve = CSVDatabase<ObserveCheep>.GetInstance(CSVObservePath);

CSVDatabase<CommentCheep> dbComment = CSVDatabase<CommentCheep>.GetInstance(CSVCommentPath);

CSVDatabase<ProposalCheep> dbProposal = CSVDatabase<ProposalCheep>.GetInstance(CSVProposalPath);

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// POST /observation: saves a new observation with the next id and the current time, and returns it.
app.MapPost("/observation", (ObservationRequest request) =>
{
    var id = IdGenerator.NextObserveId(CSVObservePath);

    var observation = new ObserveCheep(
        request.Author,
        request.Observation,
        DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        id,
        request.Location);

    dbObserve.Store(observation);

    return Results.Ok(observation);
});

// POST /comment: saves a comment through CommentService, or returns 400 Bad Request if the observation does not exist.
app.MapPost("/comment", (CommentRequest request) =>
{
    var observationId = int.Parse(request.ObservationId);

    var commentService = new CommentService(dbObserve, dbComment);

    if (!commentService.TryAddComment(
            request.Author,
            request.Comment,
            observationId,
            out var error))
    {
        return Results.BadRequest(error);
    }

    return Results.Ok();
});


// GET/observations: returns all observations as JSON.
app.MapGet("/observations", () =>
{
    return Results.Ok(dbObserve.Read());
});

// GET /comments/{observationId}: returns all comments on one observation as JSON.
app.MapGet("/comments/{observationId}", (string observationId) =>
{
    var id = int.Parse(observationId);

    return Results.Ok(dbComment.discussion(id));
});

// POST /proposal: saves a proposal through ProposalService, or returns 400 Bad Request if the observation or taxon does not exist.
app.MapPost("/proposal", (ProposalRequest request) =>
{
    var proposalService = new ProposalService(dbProposal, dbObserve);

    if (!proposalService.TryAddProposal(
        request.Author, 
        request.TaxonId, 
        request.ObservationId, 
        out var error))
    {
    return Results.BadRequest(error);
    }
    return Results.Ok();
});

// GET /proposals: returns all proposals as JSON.
app.MapGet("/proposals", () =>
{
    return Results.Ok(dbProposal.Read());
});

app.Run();

