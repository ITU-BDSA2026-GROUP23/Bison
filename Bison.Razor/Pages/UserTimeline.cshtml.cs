using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Bison.Core.DTOs;
using Bison.Core.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;

namespace Bison.Razor.Pages;

public class UserTimelineModel : PageModel
{
    private readonly IObservationService _service;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IUserService _userService;

    public List<TaxonDTO> Taxons { get; set; } = new();
    public int CurrentPage { get; set; } = 1;

    public List<ObservationDTO> Observations { get; set; } = new();

    [BindProperty]
    public bool LicenseAccepted { get; set; }

    [BindProperty]
    public string? SelectedLicense { get; set; }

    // Gets the observation service, the user manager and the user service through dependency injection.
    public UserTimelineModel(
        IObservationService service,
        UserManager<IdentityUser> userManager,
        IUserService userService)
    {
        _service = service;
        _userManager = userManager;
        _userService = userService;
    }

    // Shows one page of the observations made by the user in the URL (/<username>).
    // If no username is given, it shows the public timeline instead.
    public ActionResult OnGet(string author, [FromQuery] int page = 1)
    {
        Taxons = _service.GetTaxons();
        CurrentPage = Math.Max(1, page);
        if (author != null)
        {
            Observations = _service.GetObservationsFromAuthor(author, page);
            return Page();
        }

        Observations = _service.GetObservations(page);
        return Page();
    }

    // Saves a new observation from the form on the user's own page.
    // The username in the URL must be the logged-in user's own, so nobody can post on someone else's page.
    // Pictures are checked the same way as on the public page: valid license, max 5 MB, and JPEG, PNG or WebP.
    // Redirects afterwards, so refreshing the page does not post the observation again.
    public async Task<IActionResult> OnPostAsync(string text, IFormFile? image, string? author, int? taxonId = null) 
    {
        if (User.Identity?.IsAuthenticated != true)
            return Challenge();

        if (!ModelState.IsValid) return BadRequest("Invalid observation.");

        var user = await _userManager.GetUserAsync(User);

        if (user == null || string.IsNullOrWhiteSpace(user.Email))
            return Forbid();

        var publicUsername = _userService.GetPublicName(user.Id);
        var routeAuthor = HttpContext.GetRouteValue("author")?.ToString();

        if (publicUsername == null || !string.Equals(author, publicUsername, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(routeAuthor, publicUsername, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000)
            return BadRequest("Invalid observation text.");

        byte[]? imageData = null;
        string? imageContentType = null;

        if (image != null)
        {
            if (!LicenseAccepted)
                return BadRequest(
                    "You must accept the license when uploading an image.");
                    var allowedLicences = new[]
                    {
                        "by_license.txt",
                        "by-nc_license.txt",
                        "by-nc-nd_license.txt",
                    };
                if (string.IsNullOrWhiteSpace(SelectedLicense) || !allowedLicences.Contains(SelectedLicense))
                {
                    return BadRequest(
                        "You must select a valid license when uploading an image.");
                }

            if (image.Length == 0 || image.Length > 5 * 1024 * 1024)
                return BadRequest("Image must be between 1 byte and 5 MB.");

            using var stream = image.OpenReadStream();
            using var memoryStream = new MemoryStream();

            var buffer = new byte[81920];
            int bytesRead;

            while ((bytesRead = await stream.ReadAsync(
                buffer, 0, buffer.Length)) > 0)
            {
                if (memoryStream.Length + bytesRead > 5 * 1024 * 1024)
                    return BadRequest(
                        "Image must be between 1 byte and 5 MB.");

                memoryStream.Write(buffer, 0, bytesRead);
            }

            imageData = memoryStream.ToArray();

            bool jpeg = imageData.Length >= 3
                && imageData[0] == 0xFF
                && imageData[1] == 0xD8
                && imageData[2] == 0xFF;

            bool png = imageData.Length >= 8
                && imageData[..8].SequenceEqual(
                    new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

            bool webp = imageData.Length >= 12
                && System.Text.Encoding.ASCII.GetString(imageData, 0, 4) == "RIFF"
                && System.Text.Encoding.ASCII.GetString(imageData, 8, 4) == "WEBP";

            if (!jpeg && !png && !webp)
                return BadRequest(
                    "Image must be in JPEG, PNG, or WebP format.");

            imageContentType = jpeg ? "image/jpeg"
                : png ? "image/png"
                : "image/webp";
        }

        try
        {
            _service.AddObservation(
                text,
                user.Id,
                user.Email,
                imageData,
                imageContentType,
                image != null ? SelectedLicense : null,
                taxonId);
        }
        catch (ArgumentException ex) when (ex.ParamName == nameof(taxonId))
        {
            return BadRequest("Invalid taxon ID.");
        }

        return RedirectToPage("/UserTimeline", new { author = publicUsername });
    }
}