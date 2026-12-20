using System.Net.Http.Headers;
using System.Net.Http.Json;
using CommandLine;

// Reads the command and its arguments with the CommandLine library. Stops if the command is wrong or --help is used.
var result = CommandOptions.Parse(args);

if (result is not Parsed<object> parsed)
{
    return;
}

// The CLI does not read the CSV files itself. It sends HTTP requests to the CSV database web service,
// which must be running on this address (the port from Bison.CSVDBService's launchSettings.json).
var baseURL = "http://localhost:5090";

using HttpClient client = new();

client.DefaultRequestHeaders.Accept.Clear();
client.DefaultRequestHeaders.Accept.Add(
    new MediaTypeWithQualityHeaderValue("application/json"));

client.BaseAddress = new Uri(baseURL);

UserInterface ui = new UserInterface();

// Runs the chosen command: read commands send a GET and print the result, write commands send a POST.
// The author is always the name of the user logged in on the computer.
switch (parsed.Value)
{
    case ReadCommand:
        var observations =
            await client.GetFromJsonAsync<List<ObserveCheep>>("observations");

        ui.PrintObservations(observations);
        break;

    case ObserveCommand observe:
        var observation = new ObservationRequest(
            Environment.UserName,
            observe.Observation,
            observe.Location);

        await client.PostAsJsonAsync("observation", observation);
        break;

    case CommentCommand comment:
        var commentRequest = new CommentRequest(
            Environment.UserName,
            comment.Comment,
            comment.ObservationId.ToString());

        await client.PostAsJsonAsync("comment", commentRequest);
        break;

    case DiscussionCommand discussion:
        var comments =
            await client.GetFromJsonAsync<List<CommentCheep>>(
                $"comments/{discussion.ObservationId}");

        ui.PrintComments(comments);
        break;

    case ProposalCommand proposal:
        var proposalRequest = new ProposalRequest(
            Environment.UserName,
            proposal.TaxonId,
            proposal.ObservationId);

        await client.PostAsJsonAsync("proposal", proposalRequest);
        break;

    case ProposalsCommand:
        var proposals =
            await client.GetFromJsonAsync<List<ProposalCheep>>("proposals");

        ui.PrintProposals(proposals);
        break;

    // The web service has no location endpoint, so all observations are fetched and filtered here.
    case LocationCommand location:
        var allObservations =
            await client.GetFromJsonAsync<List<ObserveCheep>>("observations");

        var atLocation = allObservations!
            .Where(o => o.Location == location.Location);

        ui.PrintObservations(atLocation);
        break;
}

// The data the CLI sends to the web service (turned into JSON automatically).
public record ObservationRequest(
    string Author,
    string Observation,
    string Location);

public record CommentRequest(
    string Author,
    string Comment,
    string ObservationId);

public record ProposalRequest(
    string Author,
    string TaxonId,
    int ObservationId);

// The data the CLI gets back from the web service and prints. The timestamps are Unix time in seconds.
public record ObserveCheep(
    string Author,
    string Observation,
    long Timestamp,
    int id,
    string Location = "Unknown");

public record CommentCheep(
    string Author,
    string Comment,
    long Timestamp,
    int id);

public record ProposalCheep(
    string Author,
    string TaxonId,
    long Timestamp,
    int ObservationId);