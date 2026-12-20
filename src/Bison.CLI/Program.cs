using System.Net.Http.Headers;
using System.Net.Http.Json;
using CommandLine;

var result = CommandOptions.Parse(args);

if (result is not Parsed<object> parsed)
{
    return;
}

var baseURL = "http://localhost:5090";

using HttpClient client = new();

client.DefaultRequestHeaders.Accept.Clear();
client.DefaultRequestHeaders.Accept.Add(
    new MediaTypeWithQualityHeaderValue("application/json"));

client.BaseAddress = new Uri(baseURL);

UserInterface ui = new UserInterface();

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

    case LocationCommand location:
        var allObservations =
            await client.GetFromJsonAsync<List<ObserveCheep>>("observations");

        var atLocation = allObservations!
            .Where(o => o.Location == location.Location);

        ui.PrintObservations(atLocation);
        break;
}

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