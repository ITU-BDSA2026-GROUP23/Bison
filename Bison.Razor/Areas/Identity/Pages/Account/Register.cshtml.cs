using System.ComponentModel.DataAnnotations;
using Bison.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Bison.Razor.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IUserService _userService;

    // Gets the Identity managers and the user service through dependency injection.
    public RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IUserService userService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _userService = userService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [RegularExpression(@"^[A-Za-z0-9_-]{3,30}$", ErrorMessage = "Use 3–30 letters, numbers, underscores or hyphens.")]
        public string Username { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = "";
    }

    // Creates a new user from the register form, saves their public username and logs them in.
    // The Identity login name is the email, so users log in with their email, while the username is shown on posts.
    // If the username cannot be saved, the new login account is deleted again, so no account exists without a public username.
    public async Task<IActionResult> OnPostAsync()
    {
        if (!string.IsNullOrWhiteSpace(Input.Username) &&_userService.IsUsernameTaken(Input.Username))
        {
            ModelState.AddModelError(
                "Input.Username",
                "That username is already taken.");
        }

        if (!string.IsNullOrWhiteSpace(Input.Email) &&
            await _userManager.FindByEmailAsync(Input.Email) != null)
        {
            ModelState.AddModelError(
                "Input.Email",
                "This email address is already registered.");
        }

        if (!ModelState.IsValid) return Page();

        var user = new IdentityUser
        {
            UserName = Input.Email,
            Email = Input.Email
        };

        var result = await _userManager.CreateAsync(
            user, Input.Password);

        if (!result.Succeeded)
        {
            bool duplicateEmailReported = false;

            foreach (var error in result.Errors)
            {
                if (error.Code == "DuplicateUserName" ||
                    error.Code == "DuplicateEmail")
                {
                    if (!duplicateEmailReported)
                    {
                        ModelState.AddModelError(string.Empty, "This email address is already registered.");

                        duplicateEmailReported = true;
                    }
                }
                else
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            return Page();
        }

        var usernameError = _userService.SavePublicName(user.Id, Input.Email, Input.Username);

        if (usernameError != null)
        {
            var rollback = await _userManager.DeleteAsync(user);

            if (!rollback.Succeeded)
                throw new InvalidOperationException(
                    "Failed to roll back registration.");

            ModelState.AddModelError(
                "Input.Username", usernameError);

            return Page();
        }

        await _signInManager.SignInAsync(
            user, isPersistent: false);

        return LocalRedirect("/");
    }
}