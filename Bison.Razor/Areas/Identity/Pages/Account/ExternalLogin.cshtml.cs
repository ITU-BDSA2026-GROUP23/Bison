// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Bison.Core.Interfaces;

namespace Bison.Razor.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ExternalLoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserStore<IdentityUser> _userStore;
        private readonly IUserEmailStore<IdentityUser> _emailStore;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<ExternalLoginModel> _logger;
        private readonly IUserService _userService;

        // Gets the Identity managers, the logger and the user service through dependency injection.
        public ExternalLoginModel(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            IUserStore<IdentityUser> userStore,
            ILogger<ExternalLoginModel> logger,
            IEmailSender emailSender,
            IUserService userService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _logger = logger;
            _emailSender = emailSender;
            _userService = userService;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ProviderDisplayName { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string ErrorMessage { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            public string Email { get; set; }
        }
        
        // Sends anyone who opens this page directly back to the login page, because it is only used during GitHub login.
        public IActionResult OnGet() => RedirectToPage("./Login");

        // Runs when the user clicks the GitHub button: sends them to GitHub to log in, and tells GitHub to come back to OnGetCallbackAsync.
        public IActionResult OnPost(string provider, string returnUrl = null)
        {
            // Request a redirect to the external login provider.
            var redirectUrl = Url.Page("./ExternalLogin", pageHandler: "Callback", values: new { returnUrl });
            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return new ChallengeResult(provider, properties);
        }

        // Runs when GitHub sends the user back after login.
        // Known users are logged in, and get their GitHub username as public name if they do not have one yet.
        // New users get an account with their verified GitHub email and GitHub username. If a step fails,
        // the new account is deleted again, so no half-created accounts are left behind.
        public async Task<IActionResult> OnGetCallbackAsync(string returnUrl = null, string remoteError = null)
        {
            returnUrl = returnUrl ?? Url.Content("~/");
            if (remoteError != null)
            {
                ErrorMessage = $"Error from external provider: {remoteError}";
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }
            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                ErrorMessage = "Error loading external login information.";
                return RedirectToPage("./Login", new { ReturnUrl = returnUrl });
            }

            // Sign in the user with this external login provider if the user already has a login.
            var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
            if (result.Succeeded)
            {
                var user = await _userManager.FindByLoginAsync(
                    info.LoginProvider, info.ProviderKey);

                if (user != null && _userService.GetPublicName(user.Id) == null)
                {
                    var githubUsername = info.Principal.FindFirstValue("github_username");

                    var usernameError = string.IsNullOrWhiteSpace(githubUsername)
                        ? "Could not retrieve your GitHub username."
                        : _userService.SavePublicName(user.Id, user.Email, githubUsername);

                    if (usernameError != null)
                    {
                        await _signInManager.SignOutAsync();
                        ErrorMessage = usernameError;
                        return RedirectToPage("./Login");
                    }
                }

                _logger.LogInformation("{Name} logged in with {LoginProvider} provider.", info.Principal.Identity.Name, info.LoginProvider);
                return LocalRedirect(returnUrl);
            }
            if (result.IsLockedOut)
            {
                return RedirectToPage("./Lockout");
            }
            else
            {
                if (await _userManager.FindByLoginAsync(
                    info.LoginProvider, info.ProviderKey) != null)
                {
                    ErrorMessage = "Unable to sign in to your account.";
                    return RedirectToPage("./Login");
                }

                var email = info.Principal.FindFirstValue("github_verified_email");
                var githubUsername = info.Principal.FindFirstValue("github_username");

                if (string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(githubUsername))
                {
                    ErrorMessage = "GitHub must provide a username and verified email.";
                    return RedirectToPage("./Login");
                }

                if (await _userManager.FindByEmailAsync(email) != null)
                {
                    ErrorMessage = "An account with this email already exists.";
                    return RedirectToPage("./Login");
                }

                var user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);

                if (!createResult.Succeeded)
                {
                    ErrorMessage = "Could not create your account.";
                    return RedirectToPage("./Login");
                }

                var loginResult = await _userManager.AddLoginAsync(user, info);

                if (!loginResult.Succeeded)
                {
                    var rollback = await _userManager.DeleteAsync(user);

                    if (!rollback.Succeeded)
                        throw new InvalidOperationException("Failed to roll back registration.");

                    ErrorMessage = "Could not associate your GitHub account.";
                    return RedirectToPage("./Login");
                }

                var usernameError = _userService.SavePublicName(
                    user.Id, email, githubUsername);

                if (usernameError != null)
                {
                    var rollback = await _userManager.DeleteAsync(user);

                    if (!rollback.Succeeded)
                        throw new InvalidOperationException("Failed to roll back registration.");

                    ErrorMessage = usernameError;
                    return RedirectToPage("./Login");
                }

                await _signInManager.SignInAsync(
                    user, isPersistent: false, info.LoginProvider);

                return LocalRedirect(returnUrl);
            }
        }

        // Left over from the Identity template and not used anymore, because OnGetCallbackAsync creates the user with "new IdentityUser".
        private IdentityUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<IdentityUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                    $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the external login page in /Areas/Identity/Pages/Account/ExternalLogin.cshtml");
            }
        }

        // From the Identity template: gets the part of the user store that handles emails, and fails early if it is missing.
        private IUserEmailStore<IdentityUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<IdentityUser>)_userStore;
        }
    }
}
