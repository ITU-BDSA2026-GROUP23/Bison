using Bison.Core.DTOs;

namespace Bison.Core.Interfaces;

public interface IObservationService
{
    public List<ObservationDTO> GetObservations(int page);
    public List<ObservationDTO> GetObservationsFromAuthor(string author, int page);
    public List<ObservationDTO> GetObservationsFromId(int id, int page);
    public List<CommentDTO> GetCommentsFromObservation(int id);
    public List<ProposalDTO> GetProposalsFromObservation(int id);
    public List<ObservationDTO> GetObservationsByTaxon(int taxonID, int page);     
    public List<ObservationDTO> SearchObservations(string query, int page); 
    public List<TaxonDTO> GetTaxons(); 
    public UserPostsDTO GetPostsFromIdentityUser(string identityUserId);
    void ForgetUser(string identityUserId, bool keepObservations);
    
    void AddObservation(
        string text,
        string identityUserID,
        string email,
        byte[]? imageData,
        string? imageContentType,
        string? license,
        int? taxonId = null);

    void AddComment(
        int observationId,
        string text,
        string identityUserID,
        string email);

    void AddProposal(
        int observationId,
        int taxonId,
        string text,
        string identityUserID,
        string email);
}