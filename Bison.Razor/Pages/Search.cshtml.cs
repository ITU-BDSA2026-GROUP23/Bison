using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.DTOs;
using Bison.Core.Interfaces;

namespace Bison.Razor.Pages;

public class SearchModel : PageModel
{
    private readonly IObservationService _service;
    private readonly IUserService _userService;
    public List<TaxonDTO> MatchingTaxons { get; set; } = new();
    public TaxonDTO? SelectedTaxon { get; set; }
    public int CurrentPage { get; set; } = 1;

    public List<ObservationDTO> Observations { get; set; } = new();
    public List<string> Users { get; set; } = new();

    public string Query { get; set; } = "";

    // Gets the observation service and the user service through dependency injection.
    public SearchModel(
        IObservationService service,
        IUserService userService)
    {
        _service = service;
        _userService = userService;
    }

    // Shows the search results: matching taxons, users and observations for the search word (q).
    // If the word is the exact name of one taxon (like "Fiskehejre"), it jumps straight to that taxon's
    // observations, so users can search for a species by name. An unknown taxon id gives "not found".
    public IActionResult OnGet(string? q, int? taxonId, [FromQuery] int page = 1)
    {
        CurrentPage = Math.Max(1, page);

        if (!taxonId.HasValue && !string.IsNullOrWhiteSpace(q))
        {
            Query = q.Trim();

            MatchingTaxons = _service.GetTaxons()
            .Where(t =>
                t.DisplayName.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || (t.ScientificName?.Contains(Query, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

            var exactTaxonMatches = MatchingTaxons
            .Where(t =>
                string.Equals(t.DisplayName, Query, StringComparison.OrdinalIgnoreCase)
                || string.Equals(t.ScientificName, Query, StringComparison.OrdinalIgnoreCase))
            .ToList();          

            if (exactTaxonMatches.Count == 1)
            {
                return RedirectToPage("/Search",
                    new { taxonId = exactTaxonMatches[0].Id });
            }
        }

        if (taxonId.HasValue)
        {
            SelectedTaxon = _service.GetTaxons()
                .FirstOrDefault(t => t.Id == taxonId.Value);

            if (SelectedTaxon == null)
                return NotFound();

            Query = SelectedTaxon.DisplayName;

            Observations = _service.GetObservationsByTaxon(
                taxonId.Value, CurrentPage);
        }
        else if (!string.IsNullOrWhiteSpace(q))
        {
            Query = q.Trim();
            Observations = _service.SearchObservations(Query, CurrentPage);
            Users = _userService.SearchUsers(Query);
        }

        return Page();
    }
}