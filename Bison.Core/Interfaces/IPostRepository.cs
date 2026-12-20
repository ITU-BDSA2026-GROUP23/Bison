using Models;

namespace Bison.Core.Interfaces;

public interface IPostRepository
{
    List <Observation> GetObservations(int page);
    List <Observation> GetObservationsFromAuthor(string author, int page);
    List <Observation> GetObservationsFromId(int id, int page);
    List<Post> GetPostsFromIdentityUser(string identityUserId);
    List <Comment> GetCommentsFromObservation(int observationId);
    List <Proposal> GetProposalsFromObservation(int observationId);
    List <Observation> GetAllObservations();
    List<Observation> SearchObservations(string query, int page);
    List<Taxon> GetTaxons();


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
    void ForgetUser(string identityUserId, bool keepObservations);
}