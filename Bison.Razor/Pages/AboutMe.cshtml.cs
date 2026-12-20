using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Bison.Core.DTOs;
using Bison.Core.Interfaces;

namespace Bison.Razor.Pages;

// [Authorize] means only logged-in users can open this page. Others are sent to the login page.
[Authorize]
public class AboutMeModel : PageModel
{
    private readonly IObservationService _service;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IUserService _userService;
    private readonly SignInManager<IdentityUser> _signInManager;

    public string? Username { get; set; }
    public string? Email { get; set; }

    public AuthorDTO? AuthorInfo { get; set; }

    public List<ObservationDTO> Observations { get; set; } = new();
    public List<CommentDTO> Comments { get; set; } = new();
    public List<ProposalDTO> Proposals { get; set; } = new();

    // Gets the services and the Identity managers through dependency injection.
    public AboutMeModel(
        IObservationService service,
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IUserService userService)
    {
        _service = service;
        _userManager = userManager;
        _signInManager = signInManager;
        _userService = userService;
    }

    // Shows the logged-in user's username, email and all their observations, comments and proposals,
    // so users can see all the personal data we store about them (GDPR).
    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Forbid();

        Username = _userService.GetPublicName(user.Id);
        Email = user.Email;

        var userPosts = _service.GetPostsFromIdentityUser(user.Id);

        AuthorInfo = userPosts.Author;
        Observations = userPosts.Observations;
        Comments = userPosts.Comments;
        Proposals = userPosts.Proposals;

        return Page();
    }

    // Runs when the user clicks "Forget me!": removes their posts and data, deletes their login account and logs them out.
    // keepObservations decides if their observations are deleted or kept under "deleted user".
    public async Task<IActionResult> OnPostForgetMeAsync(bool keepObservations)
    {
    var user = await _userManager.GetUserAsync(User);

    if (user == null)
        return Forbid();

    _service.ForgetUser(user.Id, keepObservations);

    var result = await _userManager.DeleteAsync(user);

    if (!result.Succeeded)
    {
        return BadRequest(result.Errors);
    }
    await _signInManager.SignOutAsync();

    return RedirectToPage();
    }
}