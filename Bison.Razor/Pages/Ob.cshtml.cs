using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.DTOs;
using Bison.Core.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace Bison.Razor.Pages;

public class ObModel : PageModel
{
    private readonly IObservationService _service;
    private readonly UserManager<IdentityUser> _userManager;
    public List<ObservationDTO> Observations { get; set; }
    public List<CommentDTO> Comments { get; set; } = new();
    public List<ProposalDTO> Proposals { get; set; } = new();
    public List<TaxonDTO> Taxons { get; set; } = new();

    // Gets the observation service and the user manager through dependency injection.
    public ObModel(IObservationService service, UserManager<IdentityUser> userManager)
    {
        _service = service;
        _userManager = userManager;
    }

    // Shows one observation with its comments and proposals (/ob/{id}), or all observations if no id is given.
    // The id is read as text, so a wrong id like "abc" or one that does not exist gives "not found" instead of an error.
    public ActionResult OnGet(string? id, [FromQuery] int page = 1)
    {
        Taxons = _service.GetTaxons();

        if (!string.IsNullOrEmpty(id))
        {
            if (!int.TryParse(id, out int observationId) || observationId <= 0) return NotFound();

            Observations = _service.GetObservationsFromId(observationId, page);

            if (!Observations.Any()) return NotFound();

            Comments = _service.GetCommentsFromObservation(observationId);
            Proposals = _service.GetProposalsFromObservation(observationId);

            return Page();
        }

        Observations = _service.GetObservations(page);

        return Page();
    }

    // Saves a new comment from the comment form. Only logged-in users can comment.
    // It has its own name (OnPostComment), so the page can have two forms: one for comments and one for proposals.
    public async Task<IActionResult> OnPostCommentAsync(int observationId, string text)
    {
        if (User.Identity?.IsAuthenticated != true)
            return Challenge();

        if (observationId <= 0 || string.IsNullOrWhiteSpace(text) || text.Length > 2000)
            return BadRequest("Invalid comment.");

        var user = await _userManager.GetUserAsync(User);

        if (user == null || string.IsNullOrWhiteSpace(user.Email))
            return Forbid();

        try
        {
            _service.AddComment(observationId, text, user.Id, user.Email);
        }
        catch (ArgumentException ex) when (ex.ParamName == nameof(observationId))
        {
            return NotFound("Observation not found.");
        }

        return RedirectToPage("/Ob", new { id = observationId });
    }

    // Saves a new proposal from the proposal form. Only logged-in users can make proposals.
    // The taxon is checked against our taxon list first, so a faked form cannot save a taxon that does not exist.
    public async Task<IActionResult> OnPostProposalAsync(int observationId, int taxonId, string text)
    {
        if (User.Identity?.IsAuthenticated != true)
            return Challenge();

        if (observationId <= 0 || taxonId <= 0 ||
            string.IsNullOrWhiteSpace(text) || text.Length > 2000)
            return BadRequest("Invalid proposal.");

        var user = await _userManager.GetUserAsync(User);

        if (user == null || string.IsNullOrWhiteSpace(user.Email))
            return Forbid();

        if (!_service.GetTaxons().Any(t => t.Id == taxonId)) return BadRequest("Invalid taxon ID.");

        try
        {
            _service.AddProposal(observationId, taxonId, text, user.Id, user.Email);
        }
        catch (ArgumentException ex) when (ex.ParamName == nameof(observationId))
        {
            return NotFound("Observation not found.");
        }

        return RedirectToPage("/Ob", new { id = observationId });
    }
}
