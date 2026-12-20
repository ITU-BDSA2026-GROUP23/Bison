using Bison.Core.DTOs;
using Models;
using Bison.Core.Interfaces;


public class ObservationService : IObservationService
{
    private readonly IPostRepository _postRepository;
    private readonly ITaxonFilterService _taxonFilterService;

    // Gets the repository and the filter service through dependency injection, so they can be swapped out in tests.
    public ObservationService(IPostRepository postRepository, ITaxonFilterService taxonFilterService)
    {
        _postRepository = postRepository;
        _taxonFilterService = taxonFilterService;
    }


    // Returns one page (32) of observations of the chosen taxon and all its subtaxons.
    // It first finds the taxon on an observation, because the verified Dafny filter needs a taxon with its parents loaded.
    public List<ObservationDTO> GetObservationsByTaxon(int taxonId, int page)
    {
        var observations = _postRepository.GetAllObservations()
            .Where(o => o.Taxon != null)
            .ToList();

        Taxon? root = null;

        foreach (var observation in observations)
        {
            Taxon? current = observation.Taxon;
            while (current != null)
            {
                if (current.TaxonId == taxonId)
                {
                    root = current;
                    break;
                }

                current = current.Parent;
            }
            if (root != null)
                break;
        }

        if (root == null)
            return new List<ObservationDTO>();


        var filtered = _taxonFilterService.FilterByTaxon(root, observations);

        var paginated = filtered.Skip((Math.Max(1, page) - 1) * 32).Take(32).ToList();

        return paginated.Select(ToObservationDTO).ToList();    
    }
    // Returns one page of the public timeline as DTOs, so the pages only get the data they show.
    public List<ObservationDTO> GetObservations(int page)
    {
        var observations = _postRepository.GetObservations(page);
        return observations.Select(ToObservationDTO).ToList();    }

    // Returns one page of a user's own timeline as DTOs.
    public List<ObservationDTO> GetObservationsFromAuthor(string author, int page)
    {
        var observations = _postRepository.GetObservationsFromAuthor(author, page);
        return observations.Select(ToObservationDTO).ToList();
    }   

    // Returns the observation with the given id as a DTO, for the details page.
    public List<ObservationDTO> GetObservationsFromId(int id, int page)
    {
        var observations = _postRepository.GetObservationsFromId(id, page);
        return observations.Select(ToObservationDTO).ToList();
    }

    // Searches observations by text or author name.
    // An empty search shows the normal public timeline instead of an empty page.
    public List<ObservationDTO> SearchObservations(string query, int page)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GetObservations(page);

        var observations = _postRepository.SearchObservations(query.Trim(), page);
        return observations.Select(ToObservationDTO).ToList();
    }

    // Returns the comments on one observation as DTOs, with the time as readable text.
    public List<CommentDTO> GetCommentsFromObservation(int id)
    {
        var comments = _postRepository.GetCommentsFromObservation(id);
        return comments.Select(c => new CommentDTO(c.Author.Name, c.Text, c.TimeStamp.ToString("MM/dd/yy H:mm:ss"))).ToList();
    }

    // Returns the proposals on one observation as DTOs.
    // Shows the Danish name, or the scientific name or id if there is none, so a proposal always has a taxon name.
    public List<ProposalDTO> GetProposalsFromObservation(int id)
    {
        var proposals = _postRepository.GetProposalsFromObservation(id);
        return proposals.Select(p => new ProposalDTO(p.Author.Name, p.Text, p.TimeStamp.ToString("MM/dd/yy H:mm:ss"), p.Taxon?.VernacularName ?? p.Taxon?.ScientificName ?? p.Taxon?.dwc_TaxonID ?? "Unknown taxon",
        p.Taxon?.TaxonId)).ToList();
    }

    // Turns a Unix timestamp into readable text. Left over from the CLI version and not used anymore.
    private static string UnixTimeStampToDateTimeString(double unixTimeStamp)
    {
        // Unix timestamp is seconds past epoch
        DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
        dateTime = dateTime.AddSeconds(unixTimeStamp);
        return dateTime.ToString("MM/dd/yy H:mm:ss");
    }

    // Checks the input before saving a new observation: text must be 1-2000 characters and the user must be logged in.
    // The checks are here so bad input is stopped before it reaches the database.
    public void AddObservation(string text, string identityUserID, string email, byte[]? imageData, string? imageContentType, string? license = null, int? taxonId = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Observation text cannot be empty");
        }

        text = text.Trim();

        if (text.Length > 2000)
        {
            throw new ArgumentException("Observation text cannot exceed 2000 characters");
        }

        if (string.IsNullOrWhiteSpace(identityUserID))
        {
            throw new ArgumentException("Authenticated user is required");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required");
        }

       _postRepository.AddObservation(
        text,
        identityUserID,
        email,
        imageData,
        imageContentType,
        license,
        taxonId);
    }

    // Checks the observation id and the text (1-2000 characters) before saving a new comment.
    public void AddComment(int observationId,string text,string identityUserID,string email)
    {
        if (observationId <= 0)
        {
            throw new ArgumentException("Invalid observation ID.");
        }

        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000)
        {
            throw new ArgumentException("Invalid comment text.");            
        }

        _postRepository.AddComment(
            observationId,
            text,
            identityUserID,
            email);
    }

    // Checks the ids, the text (1-2000 characters) and that the user is logged in before saving a new proposal.
    public void AddProposal(int observationId, int taxonId, string text, string identityUserID, string email)
    {
        if (observationId <= 0)
            throw new ArgumentException("Invalid observation ID.");

        if (taxonId <= 0)
            throw new ArgumentException("Invalid taxon ID.");

        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000)
            throw new ArgumentException("Invalid proposal text.");

        if (string.IsNullOrWhiteSpace(identityUserID))
            throw new ArgumentException("Authenticated user is required");

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required");

        _postRepository.AddProposal(
            observationId,
            taxonId,
            text.Trim(),
            identityUserID,
            email);
    }

    // Collects a user's name, email and all their posts, split into observations, comments and proposals.
    // Used by the About Me page, so users can see all the data we store about them (GDPR).
    public UserPostsDTO GetPostsFromIdentityUser(string identityUserId)
    {
        var posts = _postRepository.GetPostsFromIdentityUser(identityUserId);

        var author = posts.FirstOrDefault()?.Author;

        var observations = posts
            .OfType<Observation>()
            .Select(ToObservationDTO)
            .ToList();

        var comments = posts
            .OfType<Comment>()
            .Select(c => new CommentDTO(
                c.Author.Name,
                c.Text,
                c.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
                c.Observation?.PostId
            )).ToList();

        var proposals = posts
            .OfType<Proposal>()
            .Select(p => new ProposalDTO(
                p.Author.Name,
                p.Text,
                p.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
                p.Taxon?.VernacularName
                    ?? p.Taxon?.ScientificName
                    ?? p.Taxon?.dwc_TaxonID
                    ?? "Unknown taxon",
                p.Taxon?.TaxonId,
                p.Observation?.PostId
            )).ToList();

        return new UserPostsDTO(
            author == null ? null : new AuthorDTO(author.Name, author.Email),
            observations,
            comments,
            proposals
        );
    }
    // Checks that a user id is given, then removes the user's data for the "Forget me!" button.
    public void ForgetUser(string identityUserId, bool keepObservations)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            throw new ArgumentException("User ID is required.");
        }

        _postRepository.ForgetUser(identityUserId, keepObservations);
    }

    // Returns all taxons as DTOs sorted by name, so the taxon lists on the pages are easy to read.
    public List<TaxonDTO> GetTaxons()
    {
        return _postRepository.GetTaxons()
            .Select(t => new TaxonDTO(t.dwc_TaxonID, t.VernacularName, t.TaxonId, t.ScientificName))
            .OrderBy(t => t.DisplayName)
            .ToList();
    }

    // Turns an Observation from the database into a DTO with only simple types, like the time as text.
    // Shared by all the methods above, so every page shows observations the same way.
    private static ObservationDTO ToObservationDTO(Observation o)
{
    return new ObservationDTO(
        o.Author.Name,
        o.Text,
        o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
        o.ImageData,
        o.ImageContentType,
        o.PostId,
        o.License,
        o.Taxon?.TaxonId,
        o.Taxon?.VernacularName ?? o.Taxon?.ScientificName
    );
}
}
