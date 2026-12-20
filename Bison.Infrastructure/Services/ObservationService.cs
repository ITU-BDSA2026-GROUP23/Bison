using Bison.Core.DTOs;
using Models;
using Bison.Core.Interfaces;


public class ObservationService : IObservationService
{
    private readonly IPostRepository _postRepository;
    private readonly ITaxonFilterService _taxonFilterService;

    public ObservationService(IPostRepository postRepository, ITaxonFilterService taxonFilterService)
    {
        _postRepository = postRepository;
        _taxonFilterService = taxonFilterService;
    }


    public List<ObservationDTO> GetObservationsByTaxon(int taxonId, int page)
    {
        var observations = _postRepository.GetAllObservations();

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

        return paginated.Select(o => new ObservationDTO(
            o.Author.Name,
            o.Text,
            o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            o.ImageData,
            o.ImageContentType,
            o.PostId,
            o.License
            )).ToList();
    }
    public List<ObservationDTO> GetObservations(int page)
    {
        var observations = _postRepository.GetObservations(page);
        return observations.Select(o => new ObservationDTO(
            o.Author.Name,
            o.Text,
            o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            o.ImageData,
            o.ImageContentType,
            o.PostId,
            o.License
            )).ToList();
    }

    public List<ObservationDTO> GetObservationsFromAuthor(string author, int page)
    {
        var observations = _postRepository.GetObservationsFromAuthor(author, page);
        return observations.Select(o => new ObservationDTO(
            o.Author.Name,
            o.Text,
            o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            o.ImageData,
            o.ImageContentType,
            o.PostId,
            o.License
            )).ToList();
    }   

    public List<ObservationDTO> GetObservationsFromId(int id, int page)
    {
        var observations = _postRepository.GetObservationsFromId(id, page);
        return observations.Select(o => new ObservationDTO(
            o.Author.Name,
            o.Text,
            o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            o.ImageData,
            o.ImageContentType,
            o.PostId,
            o.License
            )).ToList();
    }

    public List<ObservationDTO> SearchObservations(string query, int page)
    {
        if (string.IsNullOrWhiteSpace(query))
            return GetObservations(page);

        var observations = _postRepository.SearchObservations(query.Trim(), page);
        return observations.Select(o => new ObservationDTO(
            o.Author.Name,
            o.Text,
            o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            o.ImageData,
            o.ImageContentType,
            o.PostId,
            o.License
            )).ToList();
    }

    public List<CommentDTO> GetCommentsFromObservation(int id)
    {
        var comments = _postRepository.GetCommentsFromObservation(id);
        return comments.Select(c => new CommentDTO(c.Author.Name, c.Text, c.TimeStamp.ToString("MM/dd/yy H:mm:ss"))).ToList();
    }

    public List<ProposalDTO> GetProposalsFromObservation(int id)
    {
        var proposals = _postRepository.GetProposalsFromObservation(id);
        return proposals.Select(p => new ProposalDTO(p.Author.Name, p.Text, p.TimeStamp.ToString("MM/dd/yy H:mm:ss"), p.Taxon?.VernacularName ?? p.Taxon?.dwc_TaxonID ?? "Unknown taxon")).ToList();
    }

    private static string UnixTimeStampToDateTimeString(double unixTimeStamp)
    {
        // Unix timestamp is seconds past epoch
        DateTime dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
        dateTime = dateTime.AddSeconds(unixTimeStamp);
        return dateTime.ToString("MM/dd/yy H:mm:ss");
    }

    public void AddObservation(string text, string identityUserID, string email, byte[]? imageData, string? imageContentType, string? license)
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
        license
        );
    }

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

    public UserPostsDTO GetPostsFromIdentityUser(string identityUserId)
{
    var posts = _postRepository.GetPostsFromIdentityUser(identityUserId);

    var author = posts.FirstOrDefault()?.Author;

    var observations = posts
    .OfType<Observation>()
    .Select(o => new ObservationDTO(
        o.Author.Name,
        o.Text,
        o.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
        o.ImageData,
        o.ImageContentType,
        o.PostId,
        o.License
    )).ToList();

    var comments = posts
        .OfType<Comment>()
        .Select(c => new CommentDTO(
            c.Author.Name,
            c.Text,
            c.TimeStamp.ToString("MM/dd/yy H:mm:ss")
        )).ToList();

    var proposals = posts
        .OfType<Proposal>()
        .Select(p => new ProposalDTO(
            p.Author.Name,
            p.Text,
            p.TimeStamp.ToString("MM/dd/yy H:mm:ss"),
            p.Taxon?.VernacularName ?? p.Taxon?.dwc_TaxonID ?? "Unknown taxon"
        )).ToList();

    return new UserPostsDTO(
        author == null ? null : new AuthorDTO(author.Name, author.Email),
        observations,
        comments,
        proposals
    );
}
    public void ForgetUser(string identityUserId, bool keepObservations)
{
    if (string.IsNullOrWhiteSpace(identityUserId))
    {
        throw new ArgumentException("User ID is required.");
    }

    _postRepository.ForgetUser(identityUserId, keepObservations);
}
}
