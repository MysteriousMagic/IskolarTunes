using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IskolarTunes.Areas.Identity.Pages.Account.Manage;

// The profile now lives in Settings.
public class ProfileModel : PageModel
{
    public IActionResult OnGet() => RedirectToAction("Index", "Settings", new { area = "" }, "account");

    public IActionResult OnPost() => RedirectToAction("Index", "Settings", new { area = "" }, "account");
}