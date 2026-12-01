using System.ComponentModel.DataAnnotations;
using IskolarTunes.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IskolarTunes.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ArtistLoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ArtistAccountService _artists;
    private readonly ILogger<ArtistLoginModel> _logger;

    public ArtistLoginModel(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ArtistAccountService artists,
        ILogger<ArtistLoginModel> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _artists = artists;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IList<AuthenticationScheme> ExternalLogins { get; private set; } = Array.Empty<AuthenticationScheme>();

    [TempData]
    public string? ErrorMessage { get; set; }

    public class InputModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }

    public async Task OnGetAsync()
    {
        if (!string.IsNullOrWhiteSpace(ErrorMessage))
            ModelState.AddModelError(string.Empty, ErrorMessage);
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        await LoadExternalLoginsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadExternalLoginsAsync();
        if (!ModelState.IsValid) return Page();

        var result = await _signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null)
            {
                await _signInManager.SignOutAsync();
                _logger.LogError("A successful artist login could not resolve the account for {Email}.", Input.Email);
                ModelState.AddModelError(string.Empty, "Unable to complete sign-in. Please try again.");
                return Page();
            }

            return await CompleteArtistSignInAsync(user);
        }

        if (result.RequiresTwoFactor)
        {
            var completeUrl = Url.Page("./ArtistLogin", pageHandler: "Complete");
            return RedirectToPage("./LoginWith2fa", new
            {
                ReturnUrl = completeUrl,
                RememberMe = Input.RememberMe
            });
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("Artist account locked out.");
            return RedirectToPage("./Lockout");
        }

        ModelState.AddModelError(string.Empty, "Invalid login attempt.");
        return Page();
    }

    public async Task<IActionResult> OnGetCompleteAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToPage("./ArtistLogin");
        return await CompleteArtistSignInAsync(user);
    }

    private async Task LoadExternalLoginsAsync()
    {
        ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
    }

    private async Task<IActionResult> CompleteArtistSignInAsync(ApplicationUser? user = null)
    {
        user ??= await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToPage("./ArtistLogin");

        if (!await _userManager.IsInRoleAsync(user, RoleNames.Artist))
        {
            await _signInManager.SignOutAsync();
            ErrorMessage = "This account is not an artist account. Use the listener log-in.";
            return RedirectToPage("./ArtistLogin");
        }

        var status = await _artists.GetStatusAsync(user.Id);
        if (status is ArtistStatus.Pending or ArtistStatus.Rejected or ArtistStatus.Deactivated)
            return RedirectToPage("./ArtistPending");
        if (status == ArtistStatus.Approved)
            return LocalRedirect("/studio");

        await _signInManager.SignOutAsync();
        ErrorMessage = "This artist account cannot sign in right now.";
        return RedirectToPage("./ArtistLogin");
    }
}
